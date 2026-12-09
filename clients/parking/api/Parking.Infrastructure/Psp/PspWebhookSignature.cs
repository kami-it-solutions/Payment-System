using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Parking.Infrastructure.Psp;

// Checks the PSP's webhooks: the fixed RFC 9421 profile with HMAC-SHA256 over method, path, query and an
// RFC 9530 Content-Digest. The PSP keeps the signing side. Golden vectors keep the two in step.
public static partial class PspWebhookSignature
{
    public const string ContentDigestHeader = "Content-Digest";
    public const string SignatureInputHeader = "Signature-Input";
    public const string SignatureHeader = "Signature";

    private static readonly TimeSpan _createdWindow = TimeSpan.FromMinutes(5);

    public static SignatureCheck Verify(SignedRequest request, DateTimeOffset now, string keyId, ReadOnlySpan<byte> secret)
    {
        var input = request.SignatureInput is null ? Match.Empty : InputPattern().Match(request.SignatureInput);
        var signature = request.Signature is null ? Match.Empty : SignaturePattern().Match(request.Signature);
        if (!input.Success || !signature.Success)
        {
            return SignatureCheck.Malformed;
        }

        if (!string.Equals(input.Groups["keyid"].Value, keyId, StringComparison.Ordinal))
        {
            return SignatureCheck.UnknownKey;
        }

        var created = long.Parse(input.Groups["created"].ValueSpan, CultureInfo.InvariantCulture);
        if ((now - DateTimeOffset.FromUnixTimeSeconds(created)).Duration() > _createdWindow)
        {
            return SignatureCheck.OutsideWindow;
        }

        var contentDigest = $"sha-256=:{Convert.ToBase64String(SHA256.HashData(request.Body))}:";
        if (!string.Equals(request.ContentDigest, contentDigest, StringComparison.Ordinal))
        {
            return SignatureCheck.DigestMismatch;
        }

        var signatureParams = string.Create(
            CultureInfo.InvariantCulture,
            $"(\"@method\" \"@path\" \"@query\" \"content-digest\");created={created};keyid=\"{keyId}\";alg=\"hmac-sha256\"");
        var signatureBase = new StringBuilder()
            .Append("\"@method\": ").Append(request.Method).Append('\n')
            .Append("\"@path\": ").Append(request.Path).Append('\n')
            .Append("\"@query\": ").Append(request.Query).Append('\n')
            .Append("\"content-digest\": ").Append(contentDigest).Append('\n')
            .Append("\"@signature-params\": ").Append(signatureParams)
            .ToString();
        var expected = HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(signatureBase));

        return CryptographicOperations.FixedTimeEquals(expected, Convert.FromBase64String(signature.Groups["value"].Value))
            ? SignatureCheck.Valid
            : SignatureCheck.Mismatch;
    }

    [GeneratedRegex("""^sig1=\("@method" "@path" "@query" "content-digest"\);created=(?<created>[0-9]{1,12});keyid="(?<keyid>[A-Za-z0-9._-]{1,64})";alg="hmac-sha256"\z""")]
    private static partial Regex InputPattern();

    [GeneratedRegex("""^sig1=:(?<value>[A-Za-z0-9+/]{43}=):\z""")]
    private static partial Regex SignaturePattern();
}

public sealed record SignedRequest(
    string Method, string Path, string Query, byte[] Body, string? ContentDigest, string? SignatureInput, string? Signature);

public enum SignatureCheck
{
    Valid,
    Malformed,
    UnknownKey,
    OutsideWindow,
    DigestMismatch,
    Mismatch,
}

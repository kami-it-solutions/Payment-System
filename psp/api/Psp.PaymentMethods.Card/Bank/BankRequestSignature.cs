using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Psp.PaymentMethods.Card.Bank;

// The Bank's fixed RFC 9421 profile: HMAC-SHA256 over method, path, query and an RFC 9530 Content-Digest.
// The PSP signs its requests to the Bank with it and checks the Bank's callbacks with it.
public static partial class BankRequestSignature
{
    public const string ContentDigestHeader = "Content-Digest";
    public const string SignatureInputHeader = "Signature-Input";
    public const string SignatureHeader = "Signature";

    private static readonly TimeSpan _createdWindow = TimeSpan.FromMinutes(5);

    public static SignatureHeaders Create(
        string method, Uri requestUri, ReadOnlySpan<byte> body, long created, string keyId, ReadOnlySpan<byte> secret)
    {
        var contentDigest = ContentDigest(body);
        var signatureParams = SignatureParams(created, keyId);
        var query = string.IsNullOrEmpty(requestUri.Query) ? "?" : requestUri.Query;
        var signature = Sign(secret, SignatureBase(method, requestUri.AbsolutePath, query, contentDigest, signatureParams));

        return new SignatureHeaders(contentDigest, $"sig1={signatureParams}", $"sig1=:{Convert.ToBase64String(signature)}:");
    }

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

        var contentDigest = ContentDigest(request.Body);
        if (!string.Equals(request.ContentDigest, contentDigest, StringComparison.Ordinal))
        {
            return SignatureCheck.DigestMismatch;
        }

        var expected = Sign(
            secret,
            SignatureBase(request.Method, request.Path, request.Query, contentDigest, SignatureParams(created, keyId)));

        return CryptographicOperations.FixedTimeEquals(expected, Convert.FromBase64String(signature.Groups["value"].Value))
            ? SignatureCheck.Valid
            : SignatureCheck.Mismatch;
    }

    private static string ContentDigest(ReadOnlySpan<byte> body) => $"sha-256=:{Convert.ToBase64String(SHA256.HashData(body))}:";

    private static string SignatureParams(long created, string keyId) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"(\"@method\" \"@path\" \"@query\" \"content-digest\");created={created};keyid=\"{keyId}\";alg=\"hmac-sha256\"");

    private static string SignatureBase(string method, string path, string query, string contentDigest, string signatureParams) =>
        new StringBuilder()
            .Append("\"@method\": ").Append(method).Append('\n')
            .Append("\"@path\": ").Append(path).Append('\n')
            .Append("\"@query\": ").Append(query).Append('\n')
            .Append("\"content-digest\": ").Append(contentDigest).Append('\n')
            .Append("\"@signature-params\": ").Append(signatureParams)
            .ToString();

    private static byte[] Sign(ReadOnlySpan<byte> secret, string signatureBase) =>
        HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(signatureBase));

    [GeneratedRegex("""^sig1=\("@method" "@path" "@query" "content-digest"\);created=(?<created>[0-9]{1,12});keyid="(?<keyid>[A-Za-z0-9._-]{1,64})";alg="hmac-sha256"\z""")]
    private static partial Regex InputPattern();

    [GeneratedRegex("""^sig1=:(?<value>[A-Za-z0-9+/]{43}=):\z""")]
    private static partial Regex SignaturePattern();
}

public sealed record SignatureHeaders(string ContentDigest, string SignatureInput, string Signature);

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

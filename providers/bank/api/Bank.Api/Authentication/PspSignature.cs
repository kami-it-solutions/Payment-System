using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Bank.Api.Authentication;

// One fixed profile of RFC 9421 HTTP Message Signatures with HMAC-SHA256 and an RFC 9530 Content-Digest.
// The Bank checks the PSP's requests with it and signs its callbacks to the PSP with it.
internal static partial class PspSignature
{
    public const string InputHeader = "Signature-Input";
    public const string SignatureHeader = "Signature";
    public const string ContentDigestHeader = "Content-Digest";

    private const string CoveredComponents = "(\"@method\" \"@path\" \"@query\" \"content-digest\")";

    public static string ContentDigest(ReadOnlySpan<byte> sha256) => $"sha-256=:{Convert.ToBase64String(sha256)}:";

    public static string SignatureParams(long created, string keyId) =>
        string.Create(CultureInfo.InvariantCulture, $"{CoveredComponents};created={created};keyid=\"{keyId}\";alg=\"hmac-sha256\"");

    public static string SignatureBase(string method, string path, string query, string contentDigest, string signatureParams) =>
        SignatureBase([("@method", method), ("@path", path), ("@query", query), ("content-digest", contentDigest)], signatureParams);

    public static string SignatureBase(IEnumerable<(string Name, string Value)> components, string signatureParams)
    {
        var builder = new StringBuilder();
        foreach (var (name, value) in components)
        {
            builder.Append('"').Append(name).Append("\": ").Append(value).Append('\n');
        }

        return builder.Append("\"@signature-params\": ").Append(signatureParams).ToString();
    }

    public static byte[] Sign(ReadOnlySpan<byte> secret, string signatureBase) =>
        HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(signatureBase));

    public static SignatureHeaders Create(
        string method, Uri requestUri, ReadOnlySpan<byte> body, long created, string keyId, ReadOnlySpan<byte> secret)
    {
        var contentDigest = ContentDigest(SHA256.HashData(body));
        var signatureParams = SignatureParams(created, keyId);
        var query = string.IsNullOrEmpty(requestUri.Query) ? "?" : requestUri.Query;
        var signature = Sign(secret, SignatureBase(method, requestUri.AbsolutePath, query, contentDigest, signatureParams));

        return new SignatureHeaders(contentDigest, $"sig1={signatureParams}", $"sig1=:{Convert.ToBase64String(signature)}:");
    }

    public static bool TryParseInput(string? header, out long created, [NotNullWhen(true)] out string? keyId)
    {
        var match = header is null ? Match.Empty : InputPattern().Match(header);
        created = match.Success ? long.Parse(match.Groups["created"].ValueSpan, CultureInfo.InvariantCulture) : 0;
        keyId = match.Success ? match.Groups["keyid"].Value : null;

        return match.Success;
    }

    public static bool TryParseSignature(string? header, [NotNullWhen(true)] out byte[]? signature)
    {
        var match = header is null ? Match.Empty : SignaturePattern().Match(header);
        signature = match.Success ? Convert.FromBase64String(match.Groups["value"].Value) : null;

        return match.Success;
    }

    [GeneratedRegex("""^sig1=\("@method" "@path" "@query" "content-digest"\);created=(?<created>[0-9]{1,12});keyid="(?<keyid>[A-Za-z0-9._-]{1,64})";alg="hmac-sha256"\z""")]
    private static partial Regex InputPattern();

    [GeneratedRegex("""^sig1=:(?<value>[A-Za-z0-9+/]{43}=):\z""")]
    private static partial Regex SignaturePattern();
}

internal sealed record SignatureHeaders(string ContentDigest, string SignatureInput, string Signature);

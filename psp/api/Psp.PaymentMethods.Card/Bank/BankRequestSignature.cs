using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Psp.PaymentMethods.Card.Bank;

// The Bank's fixed RFC 9421 profile: HMAC-SHA256 over method, path, query and an RFC 9530 Content-Digest.
internal static class BankRequestSignature
{
    public const string ContentDigestHeader = "Content-Digest";
    public const string SignatureInputHeader = "Signature-Input";
    public const string SignatureHeader = "Signature";

    public static SignatureHeaders Create(
        string method, Uri requestUri, ReadOnlySpan<byte> body, long created, string keyId, ReadOnlySpan<byte> secret)
    {
        var contentDigest = $"sha-256=:{Convert.ToBase64String(SHA256.HashData(body))}:";
        var signatureParams = string.Create(
            CultureInfo.InvariantCulture,
            $"(\"@method\" \"@path\" \"@query\" \"content-digest\");created={created};keyid=\"{keyId}\";alg=\"hmac-sha256\"");
        var query = string.IsNullOrEmpty(requestUri.Query) ? "?" : requestUri.Query;

        var signatureBase = new StringBuilder()
            .Append("\"@method\": ").Append(method).Append('\n')
            .Append("\"@path\": ").Append(requestUri.AbsolutePath).Append('\n')
            .Append("\"@query\": ").Append(query).Append('\n')
            .Append("\"content-digest\": ").Append(contentDigest).Append('\n')
            .Append("\"@signature-params\": ").Append(signatureParams)
            .ToString();
        var signature = HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(signatureBase));

        return new SignatureHeaders(contentDigest, $"sig1={signatureParams}", $"sig1=:{Convert.ToBase64String(signature)}:");
    }
}

internal sealed record SignatureHeaders(string ContentDigest, string SignatureInput, string Signature);

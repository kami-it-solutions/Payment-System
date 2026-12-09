using System.Security.Cryptography;
using System.Text;
using Parking.Infrastructure.Psp;

namespace Parking.UnitTests.Infrastructure;

// The PSP signs the same vector in Psp.UnitTests MessageSignatureTests.
public sealed class PspWebhookSignatureTests
{
    private const string Secret = "golden-webhook-secret-0123456789-abcdefghijklmnopqrstuvwxyz-ABCDEF";
    private const string KeyId = "psp-webhook-1";
    private const long Created = 1796807530;
    private const string Path = "/api/psp/payment-results";

    private const string Body =
        """{"eventId":"019b0f3a-6c00-7000-8000-000000000001","merchantOrderId":"3f9c1d2e-8a47-4b6e-9c05-7d1e2f3a4b5c","transactionId":"019b0f2e-1a00-7000-8000-000000000002","status":"Succeeded","resultCode":null,"amount":"60.00","currency":"RSD","globalTransactionId":"019b0000-0000-7000-8000-000000000001","paidAt":"2026-12-09T09:12:02.654321+00:00","occurredAt":"2026-12-09T09:12:02.701234+00:00"}""";

    private const string ContentDigest = "sha-256=:E6SAD8RTj68dLs6CZepbzFvVmiZ8thVo0JR1Ji1w9Jk=:";
    private const string SignatureInput =
        "sig1=(\"@method\" \"@path\" \"@query\" \"content-digest\");created=1796807530;keyid=\"psp-webhook-1\";alg=\"hmac-sha256\"";
    private const string Signature = "sig1=:IURIo8F4zaSDgsdDSrtIXMbUWggr9zJUI348iYJVjX0=:";

    [Fact]
    public void AcceptsThePspGoldenVector() =>
        Assert.Equal(SignatureCheck.Valid, Verify(Request()));

    [Fact]
    public void RejectsAChangedBody() =>
        Assert.Equal(
            SignatureCheck.DigestMismatch,
            Verify(Request() with { Body = Encoding.UTF8.GetBytes(Body.Replace("60.00", "6.00", StringComparison.Ordinal)) }));

    [Fact]
    public void RejectsAChangedBodyWithItsOwnDigest()
    {
        var body = Encoding.UTF8.GetBytes(Body.Replace("Succeeded", "Failed", StringComparison.Ordinal));
        var digest = $"sha-256=:{Convert.ToBase64String(SHA256.HashData(body))}:";

        Assert.Equal(SignatureCheck.Mismatch, Verify(Request() with { Body = body, ContentDigest = digest }));
    }

    [Fact]
    public void RejectsAnotherPath() =>
        Assert.Equal(SignatureCheck.Mismatch, Verify(Request() with { Path = "/api/psp/other" }));

    [Fact]
    public void RejectsAnotherKeyId() =>
        Assert.Equal(
            SignatureCheck.UnknownKey,
            PspWebhookSignature.Verify(Request(), DateTimeOffset.FromUnixTimeSeconds(Created), "psp-webhook-2", Encoding.UTF8.GetBytes(Secret)));

    [Fact]
    public void RejectsAnotherSecret() =>
        Assert.Equal(
            SignatureCheck.Mismatch,
            PspWebhookSignature.Verify(Request(), DateTimeOffset.FromUnixTimeSeconds(Created), KeyId, "another-secret"u8));

    [Theory]
    [InlineData(-301)]
    [InlineData(301)]
    public void RejectsACreatedTimeOutsideFiveMinutes(int offsetSeconds) =>
        Assert.Equal(SignatureCheck.OutsideWindow, Verify(Request(), Created + offsetSeconds));

    [Theory]
    [InlineData(null, Signature)]
    [InlineData(SignatureInput, null)]
    [InlineData(SignatureInput + ", sig2=()", Signature)]
    [InlineData(SignatureInput, "sig1=:not-base64:")]
    public void RejectsOtherHeaderShapes(string? signatureInput, string? signature) =>
        Assert.Equal(SignatureCheck.Malformed, Verify(Request() with { SignatureInput = signatureInput, Signature = signature }));

    private static SignedRequest Request() =>
        new("POST", Path, "?", Encoding.UTF8.GetBytes(Body), ContentDigest, SignatureInput, Signature);

    private static SignatureCheck Verify(SignedRequest request, long now = Created) =>
        PspWebhookSignature.Verify(request, DateTimeOffset.FromUnixTimeSeconds(now), KeyId, Encoding.UTF8.GetBytes(Secret));
}

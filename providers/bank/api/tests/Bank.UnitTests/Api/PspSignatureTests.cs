using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Bank.Api.Acquiring;
using Bank.Api.Authentication;

namespace Bank.UnitTests.Api;

public sealed class PspSignatureTests
{
    [Fact]
    public void SignMatchesTheRfc9421HmacExample()
    {
        var key = Convert.FromBase64String(
            "uzvJfB4u3N0Jy4T7NZ75MDVcr8zSTInedJtkgcu46YW4XByzNJjxBdtjUkdJPBtbmHhIDi6pcl8jsasjlTMtDQ==");
        var signatureBase = PspSignature.SignatureBase(
            [("date", "Tue, 20 Apr 2021 02:07:55 GMT"), ("@authority", "example.com"), ("content-type", "application/json")],
            "(\"date\" \"@authority\" \"content-type\");created=1618884473;keyid=\"test-shared-secret\"");

        Assert.Equal("pxcQw6G3AjtMBQjwo8XzkZf/bws5LelbaMk5rGIGtE8=", Convert.ToBase64String(PspSignature.Sign(key, signatureBase)));
    }

    [Fact]
    public void ContentDigestMatchesTheRfc9530Example() =>
        Assert.Equal(
            "sha-256=:X48E9qOokqqrvdts8nOJRJN3OWDUoyWxBf7kbu9DBPE=:",
            PspSignature.ContentDigest(SHA256.HashData("{\"hello\": \"world\"}"u8)));

    [Fact]
    public void SignatureBaseFollowsTheProfile()
    {
        var signatureBase = PspSignature.SignatureBase(
            "POST", "/api/psp/payment-requests", "?", "sha-256=:abc=:", PspSignature.SignatureParams(1765000000, "psp-key-1"));

        Assert.Equal(
            "\"@method\": POST\n"
            + "\"@path\": /api/psp/payment-requests\n"
            + "\"@query\": ?\n"
            + "\"content-digest\": sha-256=:abc=:\n"
            + "\"@signature-params\": (\"@method\" \"@path\" \"@query\" \"content-digest\");created=1765000000;keyid=\"psp-key-1\";alg=\"hmac-sha256\"",
            signatureBase);
    }

    // The same vector is produced by the PSP signer in Psp.UnitTests BankRequestSignatureTests.
    [Fact]
    public void VerifierAcceptsThePspGoldenVector()
    {
        const string body =
            """{"merchantId":"384000000000001","amount":"60.00","currency":"RSD","stan":"000042","pspTimestamp":"2026-12-08T10:15:30.123456+00:00","merchantDisplayName":"NS Parking System"}""";
        const string contentDigest = "sha-256=:fHlLjay9KLtht0AiJMNOCgKG1+LTfPmcDyz/sCYMVKA=:";
        const string signatureInput =
            "sig1=(\"@method\" \"@path\" \"@query\" \"content-digest\");created=1796725000;keyid=\"psp-key-1\";alg=\"hmac-sha256\"";
        const string signatureHeader = "sig1=:rx8DrS3J7M7dWIThXRNtMnKCCtIN5HoTyeFGmbEUqG8=:";
        var secret = "golden-vector-secret-0123456789-abcdefghijklmnopqrstuvwxyz-ABCDEFGH"u8;

        Assert.Equal(contentDigest, PspSignature.ContentDigest(SHA256.HashData(Encoding.UTF8.GetBytes(body))));
        Assert.True(PspSignature.TryParseInput(signatureInput, out var created, out var keyId));
        Assert.True(PspSignature.TryParseSignature(signatureHeader, out var signature));

        var signatureBase = PspSignature.SignatureBase(
            "POST", "/api/psp/payment-requests", "?", contentDigest, PspSignature.SignatureParams(created, keyId));
        Assert.True(CryptographicOperations.FixedTimeEquals(PspSignature.Sign(secret, signatureBase), signature));
    }

    // The PSP checks the same callback vector in Psp.UnitTests BankRequestSignatureTests.
    [Fact]
    public void CallbackMatchesThePspGoldenVector()
    {
        var body = new PspPaymentResultBody(
            "384000000000001",
            "000042",
            new DateTimeOffset(2026, 12, 8, 10, 15, 30, TimeSpan.Zero).AddTicks(1234560),
            Guid.Parse("5f0c8a2e-3b7d-4c1e-9a6f-2d8b7e4c1a90"),
            "Approved",
            null,
            "60.00",
            "RSD",
            Guid.Parse("019b0000-0000-7000-8000-000000000001"),
            new DateTimeOffset(2026, 12, 8, 10, 17, 2, TimeSpan.Zero).AddTicks(6543210));
        var json = JsonSerializer.SerializeToUtf8Bytes(body, JsonSerializerOptions.Web);

        var headers = PspSignature.Create(
            "POST",
            new Uri("https://psp.test/api/bank/payment-results"),
            json,
            1796725100,
            "psp-key-1",
            "golden-vector-secret-0123456789-abcdefghijklmnopqrstuvwxyz-ABCDEFGH"u8);

        Assert.Equal(
            """{"merchantId":"384000000000001","stan":"000042","pspTimestamp":"2026-12-08T10:15:30.123456+00:00","paymentId":"5f0c8a2e-3b7d-4c1e-9a6f-2d8b7e4c1a90","status":"Approved","resultCode":null,"amount":"60.00","currency":"RSD","globalTransactionId":"019b0000-0000-7000-8000-000000000001","acquirerTimestamp":"2026-12-08T10:17:02.654321+00:00"}""",
            Encoding.UTF8.GetString(json));
        Assert.Equal("sha-256=:jo213XDQYCYws00Flowmlqtx/emH2PtPERyRmPDS/sU=:", headers.ContentDigest);
        Assert.Equal(
            "sig1=(\"@method\" \"@path\" \"@query\" \"content-digest\");created=1796725100;keyid=\"psp-key-1\";alg=\"hmac-sha256\"",
            headers.SignatureInput);
        Assert.Equal("sig1=:v1CTHneHRCyo57yiAW9ZKRpN467g6Wfv5lU9BDmD7W4=:", headers.Signature);
    }

    [Fact]
    public void TryParseInputReadsCreatedAndKeyId()
    {
        Assert.True(PspSignature.TryParseInput(
            "sig1=" + PspSignature.SignatureParams(1765000000, "psp-key-1"), out var created, out var keyId));
        Assert.Equal(1765000000, created);
        Assert.Equal("psp-key-1", keyId);
    }

    [Theory]
    [InlineData("sig1=(\"@method\" \"@path\" \"content-digest\");created=1765000000;keyid=\"psp-key-1\";alg=\"hmac-sha256\"")]
    [InlineData("sig1=(\"@method\" \"@path\" \"@query\" \"content-digest\");created=1765000000;keyid=\"psp-key-1\";alg=\"rsa-pss-sha512\"")]
    [InlineData("sig2=(\"@method\" \"@path\" \"@query\" \"content-digest\");created=1765000000;keyid=\"psp-key-1\";alg=\"hmac-sha256\"")]
    [InlineData("sig1=(\"@method\" \"@path\" \"@query\" \"content-digest\");keyid=\"psp-key-1\";created=1765000000;alg=\"hmac-sha256\"")]
    [InlineData("sig1=(\"@method\" \"@path\" \"@query\" \"content-digest\");created=1765000000;keyid=\"psp\\\"key\";alg=\"hmac-sha256\"")]
    public void TryParseInputRejectsOtherShapes(string header) => Assert.False(PspSignature.TryParseInput(header, out _, out _));

    [Theory]
    [InlineData("sig1=:not-base64:")]
    [InlineData("sig2=:pxcQw6G3AjtMBQjwo8XzkZf/bws5LelbaMk5rGIGtE8=:")]
    [InlineData("sig1=:pxcQw6G3AjtMBQjwo8XzkZf/bws5LelbaMk5rGIGtE8=:, sig2=:pxcQw6G3AjtMBQjwo8XzkZf/bws5LelbaMk5rGIGtE8=:")]
    public void TryParseSignatureRejectsOtherShapes(string header) => Assert.False(PspSignature.TryParseSignature(header, out _));
}

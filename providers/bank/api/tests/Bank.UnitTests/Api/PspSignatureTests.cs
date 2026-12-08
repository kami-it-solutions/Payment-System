using System.Security.Cryptography;
using System.Text;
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

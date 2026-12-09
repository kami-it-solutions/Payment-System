using System.Text;
using Psp.Application.Signing;

namespace Psp.UnitTests.Signing;

public sealed class MessageSignatureTests
{
    [Fact]
    public void CreateMatchesTheGoldenVector()
    {
        var headers = MessageSignature.Create(
            "POST",
            new Uri($"https://bank.test{GoldenVector.Path}"),
            Encoding.UTF8.GetBytes(GoldenVector.Body),
            GoldenVector.Created,
            GoldenVector.KeyId,
            Encoding.UTF8.GetBytes(GoldenVector.Secret));

        Assert.Equal(GoldenVector.ContentDigest, headers.ContentDigest);
        Assert.Equal(GoldenVector.SignatureInput, headers.SignatureInput);
        Assert.Equal(GoldenVector.Signature, headers.Signature);
    }

    [Fact]
    public void CreateMatchesTheWebhookGoldenVector()
    {
        var headers = MessageSignature.Create(
            "POST",
            new Uri(GoldenVector.Webhook.Url),
            Encoding.UTF8.GetBytes(GoldenVector.Webhook.Body),
            GoldenVector.Webhook.Created,
            GoldenVector.Webhook.KeyId,
            Encoding.UTF8.GetBytes(GoldenVector.Webhook.Secret));

        Assert.Equal(GoldenVector.Webhook.ContentDigest, headers.ContentDigest);
        Assert.Equal(GoldenVector.Webhook.SignatureInput, headers.SignatureInput);
        Assert.Equal(GoldenVector.Webhook.Signature, headers.Signature);
    }

    [Fact]
    public void ContentDigestMatchesTheRfc9530Example()
    {
        var headers = MessageSignature.Create(
            "POST", new Uri("https://bank.test/"), "{\"hello\": \"world\"}"u8, 0, GoldenVector.KeyId, "secret"u8);

        Assert.Equal("sha-256=:X48E9qOokqqrvdts8nOJRJN3OWDUoyWxBf7kbu9DBPE=:", headers.ContentDigest);
    }

    [Fact]
    public void QueryIsPartOfTheSignature()
    {
        var withoutQuery = Sign("https://bank.test/api/psp/payment-requests");
        var withQuery = Sign("https://bank.test/api/psp/payment-requests?stan=000042");

        Assert.NotEqual(withoutQuery.Signature, withQuery.Signature);
    }

    [Fact]
    public void VerifyAcceptsTheBankCallbackGoldenVector() =>
        Assert.Equal(SignatureCheck.Valid, Verify(CallbackRequest()));

    [Fact]
    public void VerifyAcceptsWhatCreateSigns()
    {
        var body = Encoding.UTF8.GetBytes(GoldenVector.Body);
        var headers = MessageSignature.Create(
            "POST", new Uri($"https://psp.test{GoldenVector.Path}"), body, GoldenVector.Created, GoldenVector.KeyId, Secret);
        var request = new SignedRequest(
            "POST", GoldenVector.Path, "?", body, headers.ContentDigest, headers.SignatureInput, headers.Signature);

        Assert.Equal(SignatureCheck.Valid, Verify(request, GoldenVector.Created));
    }

    [Fact]
    public void VerifyRejectsAChangedBody() =>
        Assert.Equal(
            SignatureCheck.DigestMismatch,
            Verify(CallbackRequest() with { Body = Encoding.UTF8.GetBytes(GoldenVector.Callback.Body.Replace("60.00", "6.00", StringComparison.Ordinal)) }));

    [Fact]
    public void VerifyRejectsAnotherPath() =>
        Assert.Equal(SignatureCheck.Mismatch, Verify(CallbackRequest() with { Path = "/api/bank/other" }));

    [Fact]
    public void VerifyRejectsAnotherKeyId() =>
        Assert.Equal(
            SignatureCheck.UnknownKey,
            MessageSignature.Verify(CallbackRequest(), CallbackTime(), "psp-key-2", Secret));

    [Fact]
    public void VerifyRejectsAnotherSecret() =>
        Assert.Equal(
            SignatureCheck.Mismatch,
            MessageSignature.Verify(CallbackRequest(), CallbackTime(), GoldenVector.KeyId, "another-secret"u8));

    [Theory]
    [InlineData(-301)]
    [InlineData(301)]
    public void VerifyRejectsACreatedTimeOutsideFiveMinutes(int offsetSeconds) =>
        Assert.Equal(SignatureCheck.OutsideWindow, Verify(CallbackRequest(), GoldenVector.Callback.Created + offsetSeconds));

    [Theory]
    [InlineData(null, GoldenVector.Callback.Signature)]
    [InlineData(GoldenVector.Callback.SignatureInput, null)]
    [InlineData(GoldenVector.SignatureInput + ", sig2=()", GoldenVector.Callback.Signature)]
    [InlineData(GoldenVector.Callback.SignatureInput, "sig1=:not-base64:")]
    public void VerifyRejectsOtherHeaderShapes(string? signatureInput, string? signature) =>
        Assert.Equal(
            SignatureCheck.Malformed,
            Verify(CallbackRequest() with { SignatureInput = signatureInput, Signature = signature }));

    private static ReadOnlySpan<byte> Secret => Encoding.UTF8.GetBytes(GoldenVector.Secret);

    private static DateTimeOffset CallbackTime() => DateTimeOffset.FromUnixTimeSeconds(GoldenVector.Callback.Created);

    private static SignedRequest CallbackRequest() =>
        new(
            "POST",
            GoldenVector.Callback.Path,
            "?",
            Encoding.UTF8.GetBytes(GoldenVector.Callback.Body),
            GoldenVector.Callback.ContentDigest,
            GoldenVector.Callback.SignatureInput,
            GoldenVector.Callback.Signature);

    private static SignatureCheck Verify(SignedRequest request, long? now = null) =>
        MessageSignature.Verify(
            request, DateTimeOffset.FromUnixTimeSeconds(now ?? GoldenVector.Callback.Created), GoldenVector.KeyId, Secret);

    private static SignatureHeaders Sign(string uri) =>
        MessageSignature.Create("GET", new Uri(uri), [], GoldenVector.Created, GoldenVector.KeyId, "secret"u8);
}

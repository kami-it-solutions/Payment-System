using System.Text;
using Psp.PaymentMethods.Card.Bank;

namespace Psp.UnitTests.Card;

public sealed class BankRequestSignatureTests
{
    [Fact]
    public void CreateMatchesTheGoldenVector()
    {
        var headers = BankRequestSignature.Create(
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
    public void ContentDigestMatchesTheRfc9530Example()
    {
        var headers = BankRequestSignature.Create(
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

    private static SignatureHeaders Sign(string uri) =>
        BankRequestSignature.Create("GET", new Uri(uri), [], GoldenVector.Created, GoldenVector.KeyId, "secret"u8);
}

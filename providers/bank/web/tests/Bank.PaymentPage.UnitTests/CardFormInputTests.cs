using Bank.PaymentPage.CardPayment;

namespace Bank.PaymentPage.UnitTests;

public sealed class CardFormInputTests
{
    [Fact]
    public void PaymentRequestCarriesDigitsAndFullYear()
    {
        var input = new CardFormInput
        {
            CardNumber = "4538 1700 0000 0012",
            Expiry = " 12/28 ",
            SecurityCode = "123",
            CardHolder = "MARKO PETROVIC",
        };

        var request = input.ToPaymentRequest();

        Assert.Equal("4538170000000012", request.Pan);
        Assert.Equal(12, request.ExpiryMonth);
        Assert.Equal(2028, request.ExpiryYear);
        Assert.Equal("123", request.SecurityCode);
    }
}

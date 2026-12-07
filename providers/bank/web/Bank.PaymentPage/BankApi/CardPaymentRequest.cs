namespace Bank.PaymentPage.BankApi;

internal sealed class CardPaymentRequest(string pan, int expiryMonth, int expiryYear, string securityCode)
{
    public string Pan { get; } = pan;
    public int ExpiryMonth { get; } = expiryMonth;
    public int ExpiryYear { get; } = expiryYear;
    public string SecurityCode { get; } = securityCode;
}

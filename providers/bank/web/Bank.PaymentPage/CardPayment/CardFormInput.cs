namespace Bank.PaymentPage.CardPayment;

internal sealed class CardFormInput
{
    public string? CardNumber { get; set; }
    public string? Expiry { get; set; }
    public string? SecurityCode { get; set; }
    public string? CardHolder { get; set; }
}

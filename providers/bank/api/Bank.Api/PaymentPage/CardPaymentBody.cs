namespace Bank.Api.PaymentPage;

internal sealed class CardPaymentBody
{
    public string? Pan { get; init; }
    public int? ExpiryMonth { get; init; }
    public int? ExpiryYear { get; init; }
    public string? SecurityCode { get; init; }
}

namespace Psp.PaymentMethods.Card;

public sealed class CardMerchantConfig
{
    public Guid MerchantId { get; init; }
    public required string BankMerchantId { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

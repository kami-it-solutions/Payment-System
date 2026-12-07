namespace Psp.Domain.PaymentMethods;

public sealed class MerchantPaymentMethod
{
    public Guid MerchantId { get; init; }
    public Guid PaymentMethodId { get; init; }
    public MerchantPaymentMethodStatus Status { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static MerchantPaymentMethod Subscribe(Guid merchantId, Guid paymentMethodId, DateTimeOffset now) =>
        new()
        {
            MerchantId = merchantId,
            PaymentMethodId = paymentMethodId,
            Status = MerchantPaymentMethodStatus.Active,
            UpdatedAt = now,
        };
}

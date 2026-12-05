namespace Bank.Domain.Acquiring;

public sealed class PaymentRequest
{
    public Guid Id { get; init; }
    public Guid MerchantId { get; init; }
    public required string Stan { get; init; }
    public DateTimeOffset PspTimestamp { get; init; }
    public decimal Amount { get; init; }
    public required string Currency { get; init; }
    public required string MerchantDisplayName { get; init; }
    public PaymentRequestStatus Status { get; private set; }
    public string? ResultCode { get; private set; }
    public Guid? CardId { get; private set; }
    public Guid? GlobalTransactionId { get; private set; }
    public DateTimeOffset? AcquirerTimestamp { get; private set; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; private set; }
}

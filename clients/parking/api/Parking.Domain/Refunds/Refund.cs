namespace Parking.Domain.Refunds;

// The refund worker sends it to the PSP later and fills the PSP refund id.
public sealed class Refund
{
    public Guid Id { get; init; }
    public Guid OrderId { get; init; }
    public required string Reason { get; init; }
    public Guid? PspRefundId { get; private set; }
    public RefundStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public static Refund Request(Guid id, Guid orderId, string reason, DateTimeOffset now) =>
        new()
        {
            Id = id,
            OrderId = orderId,
            Reason = reason,
            Status = RefundStatus.Pending,
            CreatedAt = now,
        };
}

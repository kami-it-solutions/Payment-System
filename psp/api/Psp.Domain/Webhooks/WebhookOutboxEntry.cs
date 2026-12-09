using Psp.Domain.Transactions;

namespace Psp.Domain.Webhooks;

public sealed class WebhookOutboxEntry
{
    public Guid Id { get; init; }
    public Guid MerchantId { get; init; }
    public Guid TransactionId { get; init; }
    public TransactionStatus EventType { get; init; }
    public required string Payload { get; init; }
    public WebhookOutboxStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTimeOffset NextAttemptAt { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? DeliveredAt { get; private set; }

    public static WebhookOutboxEntry Create(
        Guid id, Guid merchantId, Guid transactionId, TransactionStatus eventType, string payload, DateTimeOffset now) =>
        new()
        {
            Id = id,
            MerchantId = merchantId,
            TransactionId = transactionId,
            EventType = eventType,
            Payload = payload,
            Status = WebhookOutboxStatus.Pending,
            NextAttemptAt = now,
            CreatedAt = now,
        };
}

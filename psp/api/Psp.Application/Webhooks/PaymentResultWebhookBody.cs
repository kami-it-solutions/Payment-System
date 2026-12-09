namespace Psp.Application.Webhooks;

public sealed record PaymentResultWebhookBody(
    Guid EventId,
    string MerchantOrderId,
    Guid TransactionId,
    string Status,
    string? ResultCode,
    string Amount,
    string Currency,
    string? GlobalTransactionId,
    DateTimeOffset? PaidAt,
    DateTimeOffset OccurredAt);

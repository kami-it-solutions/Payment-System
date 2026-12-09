namespace Parking.Api.Psp;

internal sealed record PspPaymentResultBody(
    Guid? EventId,
    string? MerchantOrderId,
    Guid? TransactionId,
    string? Status,
    string? ResultCode,
    string? Amount,
    string? Currency,
    string? GlobalTransactionId,
    DateTimeOffset? PaidAt,
    DateTimeOffset? OccurredAt);

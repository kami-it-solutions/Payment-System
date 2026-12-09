namespace Bank.Api.Acquiring;

internal sealed record PspPaymentResultBody(
    string MerchantId,
    string Stan,
    DateTimeOffset PspTimestamp,
    Guid PaymentId,
    string Status,
    string? ResultCode,
    string Amount,
    string Currency,
    Guid GlobalTransactionId,
    DateTimeOffset AcquirerTimestamp);

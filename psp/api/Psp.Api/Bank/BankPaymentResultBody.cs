namespace Psp.Api.Bank;

internal sealed record BankPaymentResultBody(
    string? MerchantId,
    string? Stan,
    DateTimeOffset? PspTimestamp,
    Guid? PaymentId,
    string? Status,
    string? ResultCode,
    string? Amount,
    string? Currency,
    Guid? GlobalTransactionId,
    DateTimeOffset? AcquirerTimestamp);

using Psp.Domain.Common;

namespace Psp.PaymentMethods.Card.Bank;

public enum BankPaymentStatus
{
    Approved,
    Declined,
    Error,
}

public sealed record BankPaymentResult(
    string BankMerchantId,
    string Stan,
    DateTimeOffset PspTimestamp,
    Guid PaymentId,
    BankPaymentStatus Status,
    string? ResultCode,
    Money Amount,
    Guid GlobalTransactionId,
    DateTimeOffset AcquirerTimestamp);

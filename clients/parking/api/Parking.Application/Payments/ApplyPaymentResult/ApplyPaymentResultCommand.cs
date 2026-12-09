using Parking.Domain.Common;

namespace Parking.Application.Payments.ApplyPaymentResult;

public sealed record ApplyPaymentResultCommand(
    string MerchantOrderId,
    PspPaymentStatus Status,
    string? ResultCode,
    Money Amount,
    string? GlobalTransactionId,
    DateTimeOffset? PaidAt);

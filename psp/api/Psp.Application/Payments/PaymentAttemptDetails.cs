using Psp.Domain.Common;

namespace Psp.Application.Payments;

public sealed record PaymentAttemptDetails(
    Guid AttemptId, Guid TransactionId, Guid MerchantId, string MerchantDisplayName, Money Amount);

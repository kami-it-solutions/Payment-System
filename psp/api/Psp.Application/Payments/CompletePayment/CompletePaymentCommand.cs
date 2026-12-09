using Psp.Domain.Common;

namespace Psp.Application.Payments.CompletePayment;

public sealed record CompletePaymentCommand(
    Guid AttemptId,
    PaymentOutcome Outcome,
    Money Amount,
    string ProviderTransactionId,
    DateTimeOffset PaidAt,
    string? ResultCode);

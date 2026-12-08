namespace Psp.Domain.Payments;

public sealed class PaymentAttempt
{
    public Guid Id { get; init; }
    public Guid TransactionId { get; init; }
    public Guid PaymentMethodId { get; init; }
    public PaymentAttemptStatus Status { get; private set; }
    public string? RedirectUrl { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }

    public static PaymentAttempt Start(Guid id, Guid transactionId, Guid paymentMethodId, DateTimeOffset now) =>
        new()
        {
            Id = id,
            TransactionId = transactionId,
            PaymentMethodId = paymentMethodId,
            Status = PaymentAttemptStatus.Started,
            CreatedAt = now,
        };
}

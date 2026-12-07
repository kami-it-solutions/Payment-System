using Bank.Domain.Common;

namespace Bank.Domain.Issuing;

public sealed class Reservation
{
    public Guid Id { get; init; }
    public Guid PaymentRequestId { get; init; }
    public Guid AccountId { get; init; }
    public decimal Amount { get; init; }
    public required string Currency { get; init; }
    public decimal OriginalAmount { get; init; }
    public required string OriginalCurrency { get; init; }
    public ReservationStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ReleasedAt { get; private set; }

    public static Reservation Create(Guid id, Guid paymentRequestId, Guid accountId, Money amount, DateTimeOffset now) =>
        new()
        {
            Id = id,
            PaymentRequestId = paymentRequestId,
            AccountId = accountId,
            Amount = amount.Amount,
            Currency = amount.Currency,
            OriginalAmount = amount.Amount,
            OriginalCurrency = amount.Currency,
            Status = ReservationStatus.Active,
            CreatedAt = now,
        };
}

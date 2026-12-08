using Psp.Domain.Common;

namespace Psp.Domain.Transactions;

public sealed class Transaction
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public Guid Id { get; init; }
    public Guid MerchantId { get; init; }
    public required string MerchantOrderId { get; init; }
    public DateTimeOffset MerchantTimestamp { get; init; }
    public required Money Amount { get; init; }
    public TransactionStatus Status { get; private set; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public static Transaction Initiate(
        Guid id, Guid merchantId, string merchantOrderId, DateTimeOffset merchantTimestamp, Money amount, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount.Amount);

        return new Transaction
        {
            Id = id,
            MerchantId = merchantId,
            MerchantOrderId = merchantOrderId,
            MerchantTimestamp = merchantTimestamp,
            Amount = amount,
            Status = TransactionStatus.Initiated,
            ExpiresAt = now + Lifetime,
            CreatedAt = now,
        };
    }

    public bool IsExpiredAt(DateTimeOffset now) => Status == TransactionStatus.Initiated && now >= ExpiresAt;

    public bool HasSameTerms(Money amount) => Amount == amount;
}

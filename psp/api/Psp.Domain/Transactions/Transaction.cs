using Psp.Domain.Common;

namespace Psp.Domain.Transactions;

public sealed class Transaction
{
    public Guid Id { get; init; }
    public Guid MerchantId { get; init; }
    public required string MerchantOrderId { get; init; }
    public DateTimeOffset MerchantTimestamp { get; init; }
    public required Money Amount { get; init; }
    public TransactionStatus Status { get; private set; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; private set; }
}

using Psp.Domain.Transactions;

namespace Psp.Application.Transactions.InitiateTransaction;

public enum InitiateTransactionOutcome
{
    Created,
    AlreadyExists,
    TimestampOutOfWindow,
    IdempotencyConflict,
}

public sealed record InitiateTransactionResult(InitiateTransactionOutcome Outcome, Guid TransactionId, DateTimeOffset ExpiresAt)
{
    public static readonly InitiateTransactionResult TimestampOutOfWindow =
        new(InitiateTransactionOutcome.TimestampOutOfWindow, Guid.Empty, default);

    public static readonly InitiateTransactionResult IdempotencyConflict =
        new(InitiateTransactionOutcome.IdempotencyConflict, Guid.Empty, default);

    public static InitiateTransactionResult Created(Transaction transaction) =>
        new(InitiateTransactionOutcome.Created, transaction.Id, transaction.ExpiresAt);

    public static InitiateTransactionResult AlreadyExists(Transaction transaction) =>
        new(InitiateTransactionOutcome.AlreadyExists, transaction.Id, transaction.ExpiresAt);
}

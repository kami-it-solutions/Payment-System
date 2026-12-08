using Microsoft.EntityFrameworkCore;
using Psp.Domain.Transactions;

namespace Psp.Application.Transactions.InitiateTransaction;

public sealed class InitiateTransactionHandler(IPspDbContext db, TimeProvider timeProvider)
{
    public static readonly TimeSpan TimestampWindow = TimeSpan.FromMinutes(5);

    public async Task<InitiateTransactionResult> HandleAsync(
        InitiateTransactionCommand command, CancellationToken cancellationToken)
    {
        var existing = await FindAsync(command.MerchantId, command.MerchantOrderId, cancellationToken);
        if (existing is not null)
        {
            return CompareWithExisting(existing, command);
        }

        var now = timeProvider.GetUtcNow();
        if ((now - command.MerchantTimestamp).Duration() > TimestampWindow)
        {
            return InitiateTransactionResult.TimestampOutOfWindow;
        }

        var transaction = Transaction.Initiate(
            Guid.NewGuid(),
            command.MerchantId,
            command.MerchantOrderId,
            command.MerchantTimestamp.ToUniversalTime(),
            command.Amount,
            now);
        db.Set<Transaction>().Add(transaction);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            existing = await FindAsync(command.MerchantId, command.MerchantOrderId, cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return CompareWithExisting(existing, command);
        }

        return InitiateTransactionResult.Created(transaction);
    }

    private Task<Transaction?> FindAsync(Guid merchantId, string merchantOrderId, CancellationToken cancellationToken) =>
        db.Set<Transaction>().AsNoTracking().SingleOrDefaultAsync(
            t => t.MerchantId == merchantId && t.MerchantOrderId == merchantOrderId, cancellationToken);

    private static InitiateTransactionResult CompareWithExisting(Transaction existing, InitiateTransactionCommand command) =>
        existing.HasSameTerms(command.Amount)
            ? InitiateTransactionResult.AlreadyExists(existing)
            : InitiateTransactionResult.IdempotencyConflict;
}

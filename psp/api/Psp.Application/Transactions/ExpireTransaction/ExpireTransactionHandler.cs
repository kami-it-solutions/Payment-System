using Microsoft.EntityFrameworkCore;
using Psp.Application.Webhooks;
using Psp.Domain.Payments;
using Psp.Domain.Transactions;

namespace Psp.Application.Transactions.ExpireTransaction;

// Only a checkout nobody used: Initiated past its expiry and without a payment attempt.
public sealed class ExpireTransactionHandler(IPspDbContext db, TimeProvider timeProvider)
{
    public Task<bool> HandleAsync(Guid transactionId, CancellationToken cancellationToken) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(() => ExpireAsync(transactionId, cancellationToken));

    private async Task<bool> ExpireAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        await using var dbTransaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var expired = await db.Set<Transaction>()
            .Where(t => t.Id == transactionId
                && t.Status == TransactionStatus.Initiated
                && t.ExpiresAt <= now
                && !db.Set<PaymentAttempt>().Any(a => a.TransactionId == t.Id))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(t => t.Status, TransactionStatus.Expired)
                    .SetProperty(t => t.CompletedAt, now),
                cancellationToken);

        if (expired == 0)
        {
            return false;
        }

        var transaction = await db.Set<Transaction>().AsNoTracking()
            .SingleAsync(t => t.Id == transactionId, cancellationToken);
        await PaymentResultWebhooks.AddAsync(
            db, transaction, TransactionStatus.Expired, null, null, null, now, cancellationToken);

        await dbTransaction.CommitAsync(cancellationToken);
        return true;
    }
}

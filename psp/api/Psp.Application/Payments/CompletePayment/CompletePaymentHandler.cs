using Microsoft.EntityFrameworkCore;
using Psp.Application.Webhooks;
using Psp.Domain.Payments;
using Psp.Domain.Transactions;

namespace Psp.Application.Payments.CompletePayment;

// Plug-in neutral: a provider result moves the transaction and its attempt to a final status once,
// together with the webhook outbox row for the merchant.
public sealed class CompletePaymentHandler(IPspDbContext db, TimeProvider timeProvider)
{
    public Task<CompletePaymentOutcome> HandleAsync(CompletePaymentCommand command, CancellationToken cancellationToken) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(() => CompleteAsync(command, cancellationToken));

    private async Task<CompletePaymentOutcome> CompleteAsync(CompletePaymentCommand command, CancellationToken cancellationToken)
    {
        var transaction = await db.Set<PaymentAttempt>().AsNoTracking()
            .Where(a => a.Id == command.AttemptId)
            .Join(db.Set<Transaction>(), a => a.TransactionId, t => t.Id, (_, t) => t)
            .SingleOrDefaultAsync(cancellationToken);

        if (transaction is null)
        {
            return CompletePaymentOutcome.NotFound;
        }

        var (outcome, resultCode) = command.Outcome == PaymentOutcome.Succeeded && command.Amount != transaction.Amount
            ? (PaymentOutcome.Error, PaymentResultCodes.AmountMismatch)
            : (command.Outcome, command.ResultCode);
        var transactionStatus = ToTransactionStatus(outcome);
        var attemptStatus = ToAttemptStatus(outcome);
        var now = timeProvider.GetUtcNow();

        await using var dbTransaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var completed = await db.Set<Transaction>()
            .Where(t => t.Id == transaction.Id
                && (t.Status == TransactionStatus.Initiated || t.Status == TransactionStatus.Processing))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(t => t.Status, transactionStatus)
                    .SetProperty(t => t.CompletedAt, now),
                cancellationToken);

        if (completed == 0)
        {
            var stored = await db.Set<PaymentAttempt>().AsNoTracking()
                .SingleAsync(a => a.Id == command.AttemptId, cancellationToken);
            return stored.Status == attemptStatus && stored.ProviderTransactionId == command.ProviderTransactionId
                ? CompletePaymentOutcome.AlreadyApplied
                : CompletePaymentOutcome.Conflict;
        }

        await db.Set<PaymentAttempt>()
            .Where(a => a.Id == command.AttemptId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(a => a.Status, attemptStatus)
                    .SetProperty(a => a.ProviderTransactionId, command.ProviderTransactionId)
                    .SetProperty(a => a.PaidAt, command.PaidAt)
                    .SetProperty(a => a.ResultCode, resultCode)
                    .SetProperty(a => a.CompletedAt, now),
                cancellationToken);

        await PaymentResultWebhooks.AddAsync(
            db,
            transaction,
            transactionStatus,
            resultCode,
            command.ProviderTransactionId,
            transactionStatus == TransactionStatus.Succeeded ? command.PaidAt : null,
            now,
            cancellationToken);

        await dbTransaction.CommitAsync(cancellationToken);
        return CompletePaymentOutcome.Applied;
    }

    private static TransactionStatus ToTransactionStatus(PaymentOutcome outcome) => outcome switch
    {
        PaymentOutcome.Succeeded => TransactionStatus.Succeeded,
        PaymentOutcome.Failed => TransactionStatus.Failed,
        _ => TransactionStatus.Error,
    };

    private static PaymentAttemptStatus ToAttemptStatus(PaymentOutcome outcome) => outcome switch
    {
        PaymentOutcome.Succeeded => PaymentAttemptStatus.Succeeded,
        PaymentOutcome.Failed => PaymentAttemptStatus.Failed,
        _ => PaymentAttemptStatus.Error,
    };
}

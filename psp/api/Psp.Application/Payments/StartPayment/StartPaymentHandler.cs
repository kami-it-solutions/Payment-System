using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Psp.Domain.Merchants;
using Psp.Domain.PaymentMethods;
using Psp.Domain.Payments;
using Psp.Domain.Transactions;

namespace Psp.Application.Payments.StartPayment;

// The transaction stays Initiated until a plug-in hands out a payment URL, so a failed provider call can be retried.
public sealed class StartPaymentHandler(IPspDbContext db, IServiceProvider services, TimeProvider timeProvider)
{
    public async Task<StartPaymentResult> HandleAsync(StartPaymentCommand command, CancellationToken cancellationToken)
    {
        var row = await db.Set<Transaction>().AsNoTracking()
            .Where(t => t.Id == command.TransactionId)
            .Join(db.Set<Merchant>(), t => t.MerchantId, m => m.Id, (t, m) => new { Transaction = t, m.DisplayName })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return StartPaymentResult.TransactionNotFound;
        }

        var transaction = row.Transaction;
        var paymentMethodId = await FindAvailableMethodAsync(transaction.MerchantId, command.PaymentMethodCode, cancellationToken);
        var plugin = services.GetKeyedService<IPaymentMethodPlugin>(command.PaymentMethodCode);
        if (paymentMethodId is not { } methodId || plugin is null)
        {
            return StartPaymentResult.PaymentMethodNotAvailable;
        }

        var attempt = await FindAttemptAsync(transaction.Id, cancellationToken);
        if (attempt?.Status == PaymentAttemptStatus.Redirected && attempt.PaymentMethodId == methodId)
        {
            return StartPaymentResult.Redirect(new Uri(attempt.RedirectUrl!));
        }

        var now = timeProvider.GetUtcNow();
        if (transaction.Status != TransactionStatus.Initiated)
        {
            return transaction.Status == TransactionStatus.Expired
                ? StartPaymentResult.TransactionExpired
                : StartPaymentResult.TransactionAlreadyUsed;
        }

        if (transaction.IsExpiredAt(now))
        {
            return StartPaymentResult.TransactionExpired;
        }

        attempt ??= await AddAttemptAsync(transaction.Id, methodId, now, cancellationToken);
        if (attempt.PaymentMethodId != methodId)
        {
            return StartPaymentResult.PaymentAlreadyStarted;
        }

        var result = await plugin.RequestPaymentUrlAsync(
            new PaymentAttemptDetails(attempt.Id, transaction.Id, transaction.MerchantId, row.DisplayName, transaction.Amount),
            cancellationToken);

        return result.Outcome switch
        {
            PaymentUrlOutcome.Received => await MarkRedirectedAsync(attempt.Id, transaction.Id, result.PaymentUrl!, cancellationToken),
            PaymentUrlOutcome.ProviderUnavailable => StartPaymentResult.ProviderUnavailable,
            _ => StartPaymentResult.ProviderRejected,
        };
    }

    private Task<Guid?> FindAvailableMethodAsync(Guid merchantId, string code, CancellationToken cancellationToken) =>
        db.Set<PaymentMethod>()
            .Where(p => p.Code == code && p.Enabled)
            .Join(
                db.Set<MerchantPaymentMethod>().Where(s => s.MerchantId == merchantId && s.Status == MerchantPaymentMethodStatus.Active),
                p => p.Id,
                s => s.PaymentMethodId,
                (p, _) => (Guid?)p.Id)
            .SingleOrDefaultAsync(cancellationToken);

    private Task<PaymentAttempt?> FindAttemptAsync(Guid transactionId, CancellationToken cancellationToken) =>
        db.Set<PaymentAttempt>().AsNoTracking().SingleOrDefaultAsync(a => a.TransactionId == transactionId, cancellationToken);

    private async Task<PaymentAttempt> AddAttemptAsync(
        Guid transactionId, Guid paymentMethodId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var attempt = PaymentAttempt.Start(Guid.NewGuid(), transactionId, paymentMethodId, now);
        db.Set<PaymentAttempt>().Add(attempt);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return attempt;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            var existing = await FindAttemptAsync(transactionId, cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return existing;
        }
    }

    private Task<StartPaymentResult> MarkRedirectedAsync(
        Guid attemptId, Guid transactionId, Uri redirectUrl, CancellationToken cancellationToken) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var dbTransaction = await db.Database.BeginTransactionAsync(cancellationToken);

            await db.Set<PaymentAttempt>()
                .Where(a => a.Id == attemptId && a.Status == PaymentAttemptStatus.Started)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(a => a.Status, PaymentAttemptStatus.Redirected)
                        .SetProperty(a => a.RedirectUrl, redirectUrl.ToString()),
                    cancellationToken);

            await db.Set<Transaction>()
                .Where(t => t.Id == transactionId && t.Status == TransactionStatus.Initiated)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.Status, TransactionStatus.Processing), cancellationToken);

            await dbTransaction.CommitAsync(cancellationToken);
            return StartPaymentResult.Redirect(redirectUrl);
        });
}

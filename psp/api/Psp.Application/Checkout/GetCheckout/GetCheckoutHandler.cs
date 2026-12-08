using Microsoft.EntityFrameworkCore;
using Psp.Domain.Merchants;
using Psp.Domain.PaymentMethods;
using Psp.Domain.Transactions;

namespace Psp.Application.Checkout.GetCheckout;

public sealed class GetCheckoutHandler(IPspDbContext db, TimeProvider timeProvider)
{
    public async Task<CheckoutDetails?> HandleAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var row = await db.Set<Transaction>().AsNoTracking()
            .Where(t => t.Id == transactionId)
            .Join(db.Set<Merchant>(), t => t.MerchantId, m => m.Id, (t, m) => new { Transaction = t, m.DisplayName })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        var paymentMethods = await db.Set<MerchantPaymentMethod>()
            .Where(s => s.MerchantId == row.Transaction.MerchantId && s.Status == MerchantPaymentMethodStatus.Active)
            .Join(db.Set<PaymentMethod>().Where(p => p.Enabled), s => s.PaymentMethodId, p => p.Id, (_, p) => p.Code)
            .OrderBy(code => code)
            .ToListAsync(cancellationToken);

        var transaction = row.Transaction;
        return new CheckoutDetails(
            row.DisplayName,
            transaction.Amount,
            StateAt(transaction, timeProvider.GetUtcNow()),
            transaction.ExpiresAt,
            paymentMethods);
    }

    public static CheckoutState StateAt(Transaction transaction, DateTimeOffset now) =>
        transaction.Status switch
        {
            TransactionStatus.Initiated => transaction.IsExpiredAt(now) ? CheckoutState.Expired : CheckoutState.Open,
            TransactionStatus.Expired => CheckoutState.Expired,
            _ => CheckoutState.Used,
        };
}

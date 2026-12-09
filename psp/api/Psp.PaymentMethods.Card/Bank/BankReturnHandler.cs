using Microsoft.EntityFrameworkCore;
using Psp.Application;
using Psp.Application.Payments.ReturnToMerchant;
using Psp.Domain.Payments;

namespace Psp.PaymentMethods.Card.Bank;

public sealed class BankReturnHandler(IPspDbContext db, ReturnToMerchantHandler returnToMerchant)
{
    public async Task<MerchantReturn?> HandleAsync(Guid paymentId, CancellationToken cancellationToken)
    {
        var transactionId = await db.Set<CardPayment>().AsNoTracking()
            .Where(p => p.PaymentId == paymentId)
            .Join(db.Set<PaymentAttempt>(), p => p.PaymentAttemptId, a => a.Id, (_, a) => (Guid?)a.TransactionId)
            .SingleOrDefaultAsync(cancellationToken);

        return transactionId is null ? null : await returnToMerchant.HandleAsync(transactionId.Value, cancellationToken);
    }
}

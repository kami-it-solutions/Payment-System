using Microsoft.EntityFrameworkCore;
using Psp.Domain.Merchants;
using Psp.Domain.Transactions;

namespace Psp.Application.Payments.ReturnToMerchant;

// Reads the stored status only. The browser's redirect proves nothing, so it never changes a transaction.
public sealed class ReturnToMerchantHandler(IPspDbContext db, TimeProvider timeProvider, MerchantReturnTiming timing)
{
    public async Task<MerchantReturn?> HandleAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var deadline = timeProvider.GetUtcNow() + timing.Wait;

        while (true)
        {
            var row = await db.Set<Transaction>().AsNoTracking()
                .Where(t => t.Id == transactionId)
                .Join(
                    db.Set<Merchant>(),
                    t => t.MerchantId,
                    m => m.Id,
                    (t, m) => new { t.Status, t.MerchantOrderId, m.SuccessUrl, m.FailedUrl, m.ErrorUrl })
                .SingleOrDefaultAsync(cancellationToken);

            if (row is null)
            {
                return null;
            }

            var status = ToReturnStatus(row.Status);
            if (status != MerchantReturnStatus.Pending || timeProvider.GetUtcNow() >= deadline)
            {
                var url = status switch
                {
                    MerchantReturnStatus.Succeeded => row.SuccessUrl,
                    MerchantReturnStatus.Failed or MerchantReturnStatus.Expired => row.FailedUrl,
                    _ => row.ErrorUrl,
                };
                return new MerchantReturn(url, row.MerchantOrderId, status);
            }

            await Task.Delay(timing.PollInterval, timeProvider, cancellationToken);
        }
    }

    private static MerchantReturnStatus ToReturnStatus(TransactionStatus status) => status switch
    {
        TransactionStatus.Succeeded => MerchantReturnStatus.Succeeded,
        TransactionStatus.Failed => MerchantReturnStatus.Failed,
        TransactionStatus.Error => MerchantReturnStatus.Error,
        TransactionStatus.Expired => MerchantReturnStatus.Expired,
        _ => MerchantReturnStatus.Pending,
    };
}

using Bank.Domain.Acquiring;
using Microsoft.EntityFrameworkCore;

namespace Bank.Application.Acquiring.GetPaymentPage;

public sealed class GetPaymentPageHandler(IBankDbContext db, TimeProvider timeProvider)
{
    public async Task<PaymentPageDetails?> HandleAsync(Guid paymentId, CancellationToken cancellationToken)
    {
        var row = await db.Set<PaymentRequest>().AsNoTracking()
            .Where(p => p.Id == paymentId)
            .Join(db.Set<Merchant>(), p => p.MerchantId, m => m.Id, (p, m) => new { Request = p, m.PspId })
            .Join(db.Set<Psp>(), x => x.PspId, s => s.Id, (x, s) => new { x.Request, PspName = s.Name, s.ReturnUrl })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        var request = row.Request;
        return new PaymentPageDetails(
            request.MerchantDisplayName,
            row.PspName,
            request.Amount,
            StateAt(request, timeProvider.GetUtcNow()),
            request.ExpiresAt,
            row.ReturnUrl);
    }

    public static PaymentPageState StateAt(PaymentRequest request, DateTimeOffset now) =>
        request.Status switch
        {
            PaymentRequestStatus.Open => request.IsExpiredAt(now) ? PaymentPageState.Expired : PaymentPageState.Open,
            PaymentRequestStatus.Expired => PaymentPageState.Expired,
            _ => PaymentPageState.Used,
        };
}

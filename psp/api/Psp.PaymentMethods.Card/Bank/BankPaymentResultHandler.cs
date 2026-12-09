using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Psp.Application;
using Psp.Application.Payments.CompletePayment;

namespace Psp.PaymentMethods.Card.Bank;

// The Bank never learns MERCHANT_ORDER_ID, so its result is matched by MERCHANT_ID, STAN and PSP_TIMESTAMP.
public sealed class BankPaymentResultHandler(IPspDbContext db, CompletePaymentHandler completePayment)
{
    public async Task<CompletePaymentOutcome> HandleAsync(BankPaymentResult result, CancellationToken cancellationToken)
    {
        var attemptId = await db.Set<CardPayment>().AsNoTracking()
            .Where(p => p.BankMerchantId == result.BankMerchantId
                && p.Stan == result.Stan
                && p.PspTimestamp == result.PspTimestamp
                && p.PaymentId == result.PaymentId)
            .Select(p => (Guid?)p.PaymentAttemptId)
            .SingleOrDefaultAsync(cancellationToken);

        if (attemptId is null)
        {
            return CompletePaymentOutcome.NotFound;
        }

        var outcome = result.Status switch
        {
            BankPaymentStatus.Approved => PaymentOutcome.Succeeded,
            BankPaymentStatus.Declined => PaymentOutcome.Failed,
            _ => PaymentOutcome.Error,
        };

        return await completePayment.HandleAsync(
            new CompletePaymentCommand(
                attemptId.Value,
                outcome,
                result.Amount,
                result.GlobalTransactionId.ToString("D", CultureInfo.InvariantCulture),
                result.AcquirerTimestamp,
                result.ResultCode),
            cancellationToken);
    }
}

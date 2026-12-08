using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Psp.Application;
using Psp.Application.Payments;
using Psp.PaymentMethods.Card.Bank;

namespace Psp.PaymentMethods.Card;

internal sealed partial class CardPaymentPlugin(
    IPspDbContext db, BankClient bank, TimeProvider timeProvider, ILogger<CardPaymentPlugin> logger) : IPaymentMethodPlugin
{
    public async Task<PaymentUrlResult> RequestPaymentUrlAsync(PaymentAttemptDetails attempt, CancellationToken cancellationToken)
    {
        var payment = await FindAsync(attempt.AttemptId, cancellationToken) ?? await AddAsync(attempt, cancellationToken);
        if (payment is null)
        {
            LogMissingMerchantConfig(logger, attempt.MerchantId);
            return PaymentUrlResult.ProviderRejected;
        }

        var request = new BankPaymentRequest(
            payment.BankMerchantId,
            attempt.Amount.FormatAmount(),
            attempt.Amount.Currency,
            payment.Stan,
            payment.PspTimestamp,
            attempt.MerchantDisplayName);
        var response = await bank.CreatePaymentRequestAsync(request, cancellationToken);

        switch (response.Outcome)
        {
            case BankPaymentRequestOutcome.Created:
                await db.Set<CardPayment>()
                    .Where(p => p.PaymentAttemptId == attempt.AttemptId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.PaymentId, response.PaymentId), cancellationToken);
                return PaymentUrlResult.Received(response.PaymentUrl!);
            case BankPaymentRequestOutcome.Unavailable:
                LogBankUnavailable(logger, attempt.AttemptId, payment.Stan);
                return PaymentUrlResult.ProviderUnavailable;
            default:
                LogBankRejected(logger, attempt.AttemptId, payment.Stan, response.StatusCode, response.ErrorCode);
                return PaymentUrlResult.ProviderRejected;
        }
    }

    private Task<CardPayment?> FindAsync(Guid attemptId, CancellationToken cancellationToken) =>
        db.Set<CardPayment>().AsNoTracking().SingleOrDefaultAsync(p => p.PaymentAttemptId == attemptId, cancellationToken);

    private async Task<CardPayment?> AddAsync(PaymentAttemptDetails attempt, CancellationToken cancellationToken)
    {
        var bankMerchantId = await db.Set<CardMerchantConfig>()
            .Where(c => c.MerchantId == attempt.MerchantId)
            .Select(c => c.BankMerchantId)
            .SingleOrDefaultAsync(cancellationToken);

        if (bankMerchantId is null)
        {
            return null;
        }

        var stan = await db.Database
            .SqlQuery<int>($"SELECT nextval({CardModel.StanSequence}::regclass)::int AS \"Value\"")
            .SingleAsync(cancellationToken);
        var payment = CardPayment.Create(attempt.AttemptId, bankMerchantId, stan, timeProvider.GetUtcNow());
        db.Set<CardPayment>().Add(payment);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return payment;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            var existing = await FindAsync(attempt.AttemptId, cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return existing;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Merchant {MerchantId} has no card configuration.")]
    private static partial void LogMissingMerchantConfig(ILogger logger, Guid merchantId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bank unavailable for payment attempt {AttemptId} with STAN {Stan}.")]
    private static partial void LogBankUnavailable(ILogger logger, Guid attemptId, string stan);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Bank rejected payment attempt {AttemptId} with STAN {Stan}: status {StatusCode}, code {ErrorCode}.")]
    private static partial void LogBankRejected(ILogger logger, Guid attemptId, string stan, int? statusCode, string? errorCode);
}

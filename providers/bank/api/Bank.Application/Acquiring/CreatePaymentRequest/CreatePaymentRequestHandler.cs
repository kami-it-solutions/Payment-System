using Bank.Domain.Acquiring;
using Microsoft.EntityFrameworkCore;

namespace Bank.Application.Acquiring.CreatePaymentRequest;

public sealed class CreatePaymentRequestHandler(IBankDbContext db, TimeProvider timeProvider)
{
    public async Task<CreatePaymentRequestResult> HandleAsync(
        CreatePaymentRequestCommand command, CancellationToken cancellationToken)
    {
        var merchantId = await db.Set<Merchant>()
            .Where(m => m.MerchantId == command.MerchantId && m.PspId == command.PspId && m.Status == MerchantStatus.Active)
            .Select(m => (Guid?)m.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (merchantId is not { } id)
        {
            return CreatePaymentRequestResult.UnknownMerchant;
        }

        var pspTimestamp = ToDatabasePrecision(command.PspTimestamp);
        var existing = await FindAsync(id, command.Stan, pspTimestamp, cancellationToken);
        if (existing is not null)
        {
            return CompareWithExisting(existing, command);
        }

        var request = PaymentRequest.Open(
            Guid.NewGuid(), id, command.Stan, pspTimestamp, command.Amount, command.MerchantDisplayName, timeProvider.GetUtcNow());
        db.Set<PaymentRequest>().Add(request);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            existing = await FindAsync(id, command.Stan, pspTimestamp, cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return CompareWithExisting(existing, command);
        }

        return CreatePaymentRequestResult.Created(request.Id);
    }

    private Task<PaymentRequest?> FindAsync(
        Guid merchantId, string stan, DateTimeOffset pspTimestamp, CancellationToken cancellationToken) =>
        db.Set<PaymentRequest>().AsNoTracking().SingleOrDefaultAsync(
            p => p.MerchantId == merchantId && p.Stan == stan && p.PspTimestamp == pspTimestamp, cancellationToken);

    private static CreatePaymentRequestResult CompareWithExisting(PaymentRequest existing, CreatePaymentRequestCommand command) =>
        existing.HasSameTerms(command.Amount, command.MerchantDisplayName)
            ? CreatePaymentRequestResult.AlreadyExists(existing.Id)
            : CreatePaymentRequestResult.IdempotencyConflict;

    // PostgreSQL keeps microseconds, so a retry must be compared at the same precision.
    private static DateTimeOffset ToDatabasePrecision(DateTimeOffset value)
    {
        var utc = value.ToUniversalTime();
        return utc.AddTicks(-(utc.Ticks % 10));
    }
}

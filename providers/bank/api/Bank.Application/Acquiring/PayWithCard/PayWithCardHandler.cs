using System.Diagnostics;
using Bank.Application.Issuing;
using Bank.Domain.Acquiring;
using Microsoft.EntityFrameworkCore;

namespace Bank.Application.Acquiring.PayWithCard;

public sealed class PayWithCardHandler(
    IBankDbContext db, CardAuthorizer authorizer, IPspResultNotifier pspNotifier, TimeProvider timeProvider)
{
    public async Task<PayWithCardResult> HandleAsync(Guid paymentId, CardDetails card, CancellationToken cancellationToken)
    {
        var result = await db.Database.CreateExecutionStrategy()
            .ExecuteAsync(() => ProcessAsync(paymentId, card, cancellationToken));

        if (result.CompletedNow)
        {
            // The payment is saved, so the callback goes out even if the page stops waiting.
            await pspNotifier.NotifyAsync(paymentId, CancellationToken.None);
        }

        return result;
    }

    private async Task<PayWithCardResult> ProcessAsync(Guid paymentId, CardDetails card, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        var now = timeProvider.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var claimed = await db.Set<PaymentRequest>()
            .Where(p => p.Id == paymentId && p.Status == PaymentRequestStatus.Open && p.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Status, PaymentRequestStatus.Processing), cancellationToken);

        var result = claimed == 1
            ? await AuthorizeAsync(paymentId, card, now, cancellationToken)
            : await ResolveUnclaimedAsync(paymentId, now, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<PayWithCardResult> AuthorizeAsync(
        Guid paymentId, CardDetails card, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var request = await db.Set<PaymentRequest>().SingleAsync(p => p.Id == paymentId, cancellationToken);
        var authorization = await authorizer.AuthorizeAsync(request.Id, card, request.Amount, now, cancellationToken);
        var globalTransactionId = Guid.CreateVersion7(now);

        switch (authorization.Decision)
        {
            case AuthorizationDecision.Approved:
                request.Approve(authorization.CardId!.Value, globalTransactionId, now);
                break;
            case AuthorizationDecision.Declined:
                request.Decline(authorization.ResultCode!, authorization.CardId, globalTransactionId, now);
                break;
            default:
                request.Fail(authorization.ResultCode!, authorization.CardId, globalTransactionId, now);
                break;
        }

        await db.SaveChangesAsync(cancellationToken);
        return PayWithCardResult.Completed(request, completedNow: true);
    }

    private async Task<PayWithCardResult> ResolveUnclaimedAsync(Guid paymentId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var expired = await db.Set<PaymentRequest>()
            .Where(p => p.Id == paymentId && p.Status == PaymentRequestStatus.Open && p.ExpiresAt <= now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Status, PaymentRequestStatus.Expired), cancellationToken);

        if (expired == 1)
        {
            return PayWithCardResult.Expired;
        }

        var request = await db.Set<PaymentRequest>().AsNoTracking().SingleOrDefaultAsync(p => p.Id == paymentId, cancellationToken);
        return request switch
        {
            null => PayWithCardResult.NotFound,
            { Status: PaymentRequestStatus.Expired } => PayWithCardResult.Expired,
            { IsCompleted: true } => PayWithCardResult.Completed(request, completedNow: false),
            _ => throw new UnreachableException($"Payment request {paymentId} is {request.Status} after its claim failed."),
        };
    }
}

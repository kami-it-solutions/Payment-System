using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Parking.Application.Sessions;
using Parking.Domain.Orders;
using Parking.Domain.Refunds;
using Parking.Domain.Sessions;
using Parking.Domain.Zones;

namespace Parking.Application.Payments.ApplyPaymentResult;

// Applies the PSP webhook once per order. A success activates the session, or asks for a refund when it cannot start.
public sealed partial class ApplyPaymentResultHandler(
    IParkingDbContext db, TimeProvider timeProvider, ILogger<ApplyPaymentResultHandler> logger)
{
    public Task<ApplyPaymentResultOutcome> HandleAsync(ApplyPaymentResultCommand command, CancellationToken cancellationToken) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(() => ApplyAsync(command, cancellationToken));

    private async Task<ApplyPaymentResultOutcome> ApplyAsync(
        ApplyPaymentResultCommand command, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // The row lock makes a repeated webhook for the same order wait and then see the first result.
        var orderIds = await db.Database
            .SqlQuery<Guid>($"SELECT id FROM parking_order WHERE merchant_order_id = {command.MerchantOrderId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        if (orderIds is not [var orderId])
        {
            return ApplyPaymentResultOutcome.OrderNotFound;
        }

        var order = await db.Set<ParkingOrder>().SingleAsync(o => o.Id == orderId, cancellationToken);

        if (order.IsCompleted)
        {
            return IsSameResult(order, command) ? ApplyPaymentResultOutcome.AlreadyApplied : ApplyPaymentResultOutcome.Conflict;
        }

        var now = timeProvider.GetUtcNow();
        switch (command.Status)
        {
            case PspPaymentStatus.Succeeded:
                await ActivateAsync(order, command, now, cancellationToken);
                break;
            case PspPaymentStatus.Error when command.ResultCode == RefundReasons.AmountMismatch:
                RequestRefund(order, command, RefundReasons.AmountMismatch, now);
                break;
            default:
                order.Complete(ToOrderStatus(command.Status), command.GlobalTransactionId, null, now);
                break;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ApplyPaymentResultOutcome.Applied;
    }

    private async Task ActivateAsync(
        ParkingOrder order, ApplyPaymentResultCommand command, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (command.Amount != order.Amount)
        {
            RequestRefund(order, command, RefundReasons.AmountMismatch, now);
            return;
        }

        var zone = await db.Set<Zone>().AsNoTracking()
            .Include(z => z.Tariffs)
            .SingleAsync(z => z.Id == order.ZoneId, cancellationToken);
        if (ZonePricing.Quote(zone, now).PaidHoursEnd is not { } paidHoursEnd)
        {
            RequestRefund(order, command, RefundReasons.PaidHoursEnded, now);
            return;
        }

        // A session started by another order at the same moment fails on the unique index, and the webhook is retried.
        if (await ActiveSessions.ExistsAsync(db, order.Plate, order.ZoneId, now, cancellationToken))
        {
            RequestRefund(order, command, RefundReasons.ActiveSessionExists, now);
            return;
        }

        var session = ParkingSession.StartNew(Guid.NewGuid(), order, now, paidHoursEnd);
        db.Set<ParkingSession>().Add(session);
        order.Complete(OrderStatus.Paid, command.GlobalTransactionId, command.PaidAt, now, session.Id);
        LogActivated(logger, order.Id, session.Id, session.EndsAt);
    }

    private void RequestRefund(ParkingOrder order, ApplyPaymentResultCommand command, string reason, DateTimeOffset now)
    {
        db.Set<Refund>().Add(Refund.Request(Guid.NewGuid(), order.Id, reason, now));
        order.Complete(OrderStatus.RefundPending, command.GlobalTransactionId, command.PaidAt, now);
        LogRefundPending(logger, order.Id, reason);
    }

    private static OrderStatus ToOrderStatus(PspPaymentStatus status) => status switch
    {
        PspPaymentStatus.Failed => OrderStatus.Failed,
        PspPaymentStatus.Expired => OrderStatus.Expired,
        _ => OrderStatus.Error,
    };

    private static bool IsSameResult(ParkingOrder order, ApplyPaymentResultCommand command)
    {
        var sameStatus = command.Status switch
        {
            PspPaymentStatus.Succeeded => order.Status is OrderStatus.Paid or OrderStatus.RefundPending,
            PspPaymentStatus.Error => order.Status is OrderStatus.Error or OrderStatus.RefundPending,
            _ => order.Status == ToOrderStatus(command.Status),
        };

        return sameStatus && order.GlobalTransactionId == command.GlobalTransactionId;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} is paid and session {SessionId} is active until {EndsAt}.")]
    private static partial void LogActivated(ILogger logger, Guid orderId, Guid sessionId, DateTimeOffset endsAt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Order {OrderId} is paid but its session cannot start ({Reason}), so it waits for a refund.")]
    private static partial void LogRefundPending(ILogger logger, Guid orderId, string reason);
}

using Microsoft.EntityFrameworkCore;
using Parking.Application.Payments;
using Parking.Application.Sessions;
using Parking.Domain.Common;
using Parking.Domain.Orders;
using Parking.Domain.Vehicles;
using Parking.Domain.Zones;

namespace Parking.Application.Orders.CreateOrder;

public sealed class CreateOrderHandler(IParkingDbContext db, IPspClient psp, TimeProvider timeProvider)
{
    public async Task<CreateOrderResult> HandleAsync(CreateOrderCommand command, CancellationToken cancellationToken)
    {
        var sameKey = await FindByIdempotencyKeyAsync(command, cancellationToken);
        if (sameKey is not null)
        {
            return IsSameRequest(sameKey, command)
                ? await ContinueAsync(sameKey, CreateOrderOutcome.AlreadyExists, cancellationToken)
                : CreateOrderResult.IdempotencyConflict;
        }

        var zone = await db.Set<Zone>().AsNoTracking()
            .Include(z => z.Tariffs)
            .SingleOrDefaultAsync(z => z.Id == command.ZoneId && z.Status == ZoneStatus.Active, cancellationToken);
        if (zone is null)
        {
            return CreateOrderResult.ZoneNotFound;
        }

        var vehicle = await db.Set<Vehicle>().AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == command.VehicleId && v.UserId == command.UserId, cancellationToken);
        if (vehicle is null)
        {
            return CreateOrderResult.VehicleNotFound;
        }

        var now = timeProvider.GetUtcNow();
        var quote = ZonePricing.Quote(zone, now);
        if (!quote.IsPaidNow)
        {
            return CreateOrderResult.OutsidePaidHours;
        }

        if (FindPrice(quote, command, now) is not { } priced)
        {
            return CreateOrderResult.DurationNotAllowed;
        }

        var (price, durationMinutes) = priced;

        if (price != command.ShownPrice)
        {
            return CreateOrderResult.PriceChanged(price);
        }

        if (await ActiveSessions.ExistsAsync(db, vehicle.Plate, zone.Id, now, cancellationToken))
        {
            return CreateOrderResult.ActiveSessionExists;
        }

        var pending = await FindPendingAsync(vehicle.Plate, zone.Id, cancellationToken);
        if (pending is not null && !pending.IsPendingPast(now))
        {
            return await ContinueAsync(pending, CreateOrderOutcome.AlreadyExists, cancellationToken);
        }

        pending?.Expire();

        var order = ParkingOrder.CreateNewSession(
            Guid.NewGuid(),
            command.UserId,
            command.IdempotencyKey,
            vehicle.Id,
            vehicle.Plate,
            zone.Id,
            command.Pricing,
            durationMinutes,
            price,
            now);
        db.Set<ParkingOrder>().Add(order);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another request for the same key or the same plate and zone won the race.
            db.ChangeTracker.Clear();
            var winner = await FindByIdempotencyKeyAsync(command, cancellationToken)
                ?? await FindPendingAsync(vehicle.Plate, zone.Id, cancellationToken);
            if (winner is null)
            {
                throw;
            }

            return winner.IdempotencyKey != command.IdempotencyKey || IsSameRequest(winner, command)
                ? await ContinueAsync(winner, CreateOrderOutcome.AlreadyExists, cancellationToken)
                : CreateOrderResult.IdempotencyConflict;
        }

        return await ContinueAsync(order, CreateOrderOutcome.Created, cancellationToken);
    }

    private static (Money Price, short Minutes)? FindPrice(ZoneQuote quote, CreateOrderCommand command, DateTimeOffset now)
    {
        if (command.Pricing == OrderPricing.DayTicket)
        {
            return quote.DayTicket is { } dayTicket
                ? (dayTicket.Price, (short)Math.Ceiling((dayTicket.EndsAt - now).TotalMinutes))
                : null;
        }

        return command.DurationMinutes is { } minutes && quote.FindDuration(minutes) is { } duration
            ? (duration.Price, duration.Minutes)
            : null;
    }

    // Init is idempotent on MERCHANT_ORDER_ID, so a pending order without a checkout URL can always ask again.
    private async Task<CreateOrderResult> ContinueAsync(
        ParkingOrder order, CreateOrderOutcome outcome, CancellationToken cancellationToken)
    {
        if (order.CheckoutUrl is not null)
        {
            return new CreateOrderResult(outcome, order.Id, new Uri(order.CheckoutUrl));
        }

        if (order.Status != OrderStatus.Pending)
        {
            return CreateOrderResult.ProviderError;
        }

        var request = new PspTransactionRequest(order.MerchantOrderId, timeProvider.GetUtcNow(), order.Amount);
        var result = await psp.InitiateTransactionAsync(request, cancellationToken);

        switch (result.Outcome)
        {
            case PspTransactionOutcome.Initiated:
                order.AttachCheckout(result.TransactionId, result.CheckoutUrl!);
                await db.SaveChangesAsync(cancellationToken);
                return new CreateOrderResult(outcome, order.Id, result.CheckoutUrl);
            case PspTransactionOutcome.Rejected:
                order.MarkError();
                await db.SaveChangesAsync(cancellationToken);
                return CreateOrderResult.ProviderError;
            default:
                return CreateOrderResult.ProviderUnavailable;
        }
    }

    private Task<ParkingOrder?> FindByIdempotencyKeyAsync(CreateOrderCommand command, CancellationToken cancellationToken) =>
        db.Set<ParkingOrder>().SingleOrDefaultAsync(
            o => o.UserId == command.UserId && o.IdempotencyKey == command.IdempotencyKey, cancellationToken);

    private Task<ParkingOrder?> FindPendingAsync(string plate, Guid zoneId, CancellationToken cancellationToken) =>
        db.Set<ParkingOrder>().SingleOrDefaultAsync(
            o => o.Plate == plate && o.ZoneId == zoneId && o.Type == OrderType.NewSession && o.Status == OrderStatus.Pending,
            cancellationToken);

    private static bool IsSameRequest(ParkingOrder order, CreateOrderCommand command) =>
        order.ZoneId == command.ZoneId
        && order.VehicleId == command.VehicleId
        && order.Pricing == command.Pricing
        && (command.Pricing == OrderPricing.DayTicket || order.DurationMinutes == command.DurationMinutes)
        && order.Amount == command.ShownPrice;
}

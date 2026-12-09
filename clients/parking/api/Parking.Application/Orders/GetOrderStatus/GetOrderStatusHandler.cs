using Microsoft.EntityFrameworkCore;
using Parking.Domain.Orders;
using Parking.Domain.Sessions;
using Parking.Domain.Zones;

namespace Parking.Application.Orders.GetOrderStatus;

// Reads only what Parking already knows. The return page never learns the outcome from the redirect.
public sealed class GetOrderStatusHandler(IParkingDbContext db)
{
    public Task<OrderStatusDetails?> HandleAsync(Guid userId, string merchantOrderId, CancellationToken cancellationToken) =>
        db.Set<ParkingOrder>().AsNoTracking()
            .Where(o => o.UserId == userId && o.MerchantOrderId == merchantOrderId)
            .Join(db.Set<Zone>(), o => o.ZoneId, z => z.Id, (o, z) => new { Order = o, ZoneName = z.Name })
            .GroupJoin(
                db.Set<ParkingSession>(),
                x => x.Order.SessionId,
                s => (Guid?)s.Id,
                (x, sessions) => new { x.Order, x.ZoneName, Sessions = sessions })
            .SelectMany(
                x => x.Sessions.DefaultIfEmpty(),
                (x, s) => new OrderStatusDetails(
                    x.Order.Id,
                    x.Order.Status,
                    x.ZoneName,
                    x.Order.Plate,
                    x.Order.Amount,
                    s == null ? null : new SessionPeriod(s.StartsAt, s.EndsAt)))
            .SingleOrDefaultAsync(cancellationToken);
}

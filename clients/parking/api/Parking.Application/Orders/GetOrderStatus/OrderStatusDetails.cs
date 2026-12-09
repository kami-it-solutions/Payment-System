using Parking.Domain.Common;
using Parking.Domain.Orders;

namespace Parking.Application.Orders.GetOrderStatus;

public sealed record OrderStatusDetails(
    Guid OrderId,
    OrderStatus Status,
    string ZoneName,
    string Plate,
    Money Amount,
    SessionPeriod? Session);

public sealed record SessionPeriod(DateTimeOffset StartsAt, DateTimeOffset EndsAt);

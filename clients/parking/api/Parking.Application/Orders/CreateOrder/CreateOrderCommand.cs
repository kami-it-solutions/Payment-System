using Parking.Domain.Common;
using Parking.Domain.Orders;

namespace Parking.Application.Orders.CreateOrder;

public sealed record CreateOrderCommand(
    Guid UserId,
    string IdempotencyKey,
    Guid ZoneId,
    Guid VehicleId,
    OrderPricing Pricing,
    short? DurationMinutes,
    Money ShownPrice);

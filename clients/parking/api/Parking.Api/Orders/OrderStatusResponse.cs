namespace Parking.Api.Orders;

internal sealed record OrderStatusResponse(
    Guid OrderId,
    string Status,
    string ZoneName,
    string Plate,
    string Amount,
    string Currency,
    OrderSessionResponse? Session);

internal sealed record OrderSessionResponse(DateTimeOffset StartsAt, DateTimeOffset EndsAt);

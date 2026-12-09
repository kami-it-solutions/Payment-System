namespace Parking.Api.Orders;

internal sealed record CreateOrderBody(
    Guid? ZoneId, Guid? VehicleId, string? Pricing, int? DurationMinutes, string? Amount, string? Currency);

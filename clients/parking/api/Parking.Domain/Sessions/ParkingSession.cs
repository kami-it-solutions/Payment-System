using Parking.Domain.Orders;

namespace Parking.Domain.Sessions;

public sealed class ParkingSession
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public Guid VehicleId { get; init; }
    public required string Plate { get; init; }
    public Guid ZoneId { get; init; }
    public DateTimeOffset StartsAt { get; init; }
    public DateTimeOffset EndsAt { get; private set; }
    public SessionStatus Status { get; private set; }
    public short ExtensionCount { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }

    // Starts when Parking activates it. Parking is free after the paid hours, so the end never runs past them.
    public static ParkingSession StartNew(Guid id, ParkingOrder order, DateTimeOffset now, DateTimeOffset paidHoursEnd)
    {
        var paidEnd = order.Pricing == OrderPricing.DayTicket ? paidHoursEnd : now.AddMinutes(order.DurationMinutes);

        return new ParkingSession
        {
            Id = id,
            UserId = order.UserId,
            VehicleId = order.VehicleId,
            Plate = order.Plate,
            ZoneId = order.ZoneId,
            StartsAt = now,
            EndsAt = (paidEnd < paidHoursEnd ? paidEnd : paidHoursEnd).ToUniversalTime(),
            Status = SessionStatus.Active,
            CreatedAt = now,
        };
    }
}

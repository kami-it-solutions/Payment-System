namespace Parking.Domain.Zones;

public sealed class ZoneTariff
{
    public Guid Id { get; init; }
    public Guid ZoneId { get; init; }
    public TariffDays DaysOfWeek { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public decimal PricePerHour { get; init; }
}

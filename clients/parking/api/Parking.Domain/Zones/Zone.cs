namespace Parking.Domain.Zones;

public sealed class Zone
{
    public Guid Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public ZoneKind Kind { get; init; }
    public required string Currency { get; init; }
    public short MinDurationMinutes { get; init; }
    public short? MaxDurationMinutes { get; init; }
    public short DurationStepMinutes { get; init; }
    public bool ExtensionAllowed { get; init; }
    public short? MaxExtensions { get; init; }
    public short? RestartCooldownMinutes { get; init; }
    public decimal? DayTicketPrice { get; init; }
    public ZoneStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
    public ICollection<ZoneTariff> Tariffs { get; } = [];
}

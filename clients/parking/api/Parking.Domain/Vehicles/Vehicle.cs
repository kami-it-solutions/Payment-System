namespace Parking.Domain.Vehicles;

public sealed class Vehicle
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public required string Plate { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

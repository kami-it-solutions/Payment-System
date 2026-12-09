namespace Parking.Domain.Zones;

[Flags]
public enum TariffDays : short
{
    Monday = 1,
    Tuesday = 2,
    Wednesday = 4,
    Thursday = 8,
    Friday = 16,
    Saturday = 32,
    Sunday = 64,
}

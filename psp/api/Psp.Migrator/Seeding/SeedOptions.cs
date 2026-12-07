namespace Psp.Migrator.Seeding;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; }
    public Uri? ParkingBaseUrl { get; set; }
    public string? ParkingKeyId { get; set; }
    public string? ParkingKeySecret { get; set; }
}

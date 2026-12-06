namespace Bank.Migrator.Seeding;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; }
    public Uri? PspBaseUrl { get; set; }
    public string? PspKeyId { get; set; }
    public string? PspSecret { get; set; }
}

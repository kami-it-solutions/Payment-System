namespace Bank.Infrastructure.Issuing;

public sealed class IssuingKeysOptions
{
    public const string SectionName = "Issuing";
    public const int MinimumKeyLength = 32;

    public string PanHashKey { get; set; } = "";
    public string SecurityCodeKey { get; set; } = "";
}

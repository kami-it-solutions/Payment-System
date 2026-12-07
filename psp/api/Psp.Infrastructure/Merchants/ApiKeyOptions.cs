namespace Psp.Infrastructure.Merchants;

public sealed class ApiKeyOptions
{
    public const string SectionName = "ApiKeys";
    public const int MinimumKeyLength = 32;

    public string HashKey { get; set; } = "";
}

using System.Text.RegularExpressions;

namespace Parking.Infrastructure.Psp;

public sealed partial class PspOptions
{
    public const string SectionName = "Psp";

    public Uri? BaseAddress { get; set; }
    public string ApiKey { get; set; } = "";

    public static bool IsValidApiKey(string apiKey) => ApiKeyPattern().IsMatch(apiKey);

    [GeneratedRegex(@"^psp_[A-Za-z0-9-]+_[A-Za-z0-9]{32,}\z")]
    private static partial Regex ApiKeyPattern();
}

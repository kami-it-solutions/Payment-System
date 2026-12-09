using System.Text.RegularExpressions;

namespace Parking.Infrastructure.Psp;

public sealed partial class PspWebhookOptions
{
    public const string SectionName = "PspWebhook";
    public const int MinimumSecretLength = 32;

    public string KeyId { get; set; } = "";
    public string Secret { get; set; } = "";

    public static bool IsValidKeyId(string keyId) => KeyIdPattern().IsMatch(keyId);

    [GeneratedRegex(@"^[A-Za-z0-9._-]{1,64}\z")]
    private static partial Regex KeyIdPattern();
}

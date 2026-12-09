namespace Psp.Infrastructure.Merchants;

public sealed class WebhookKeysOptions
{
    public const string SectionName = "Webhooks";
    public const int MinimumKeyLength = 32;

    public string EncryptionKey { get; set; } = "";
}

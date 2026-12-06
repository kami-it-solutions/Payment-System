namespace Bank.Infrastructure.Acquiring;

public sealed class AcquiringKeysOptions
{
    public const string SectionName = "Acquiring";
    public const int MinimumKeyLength = 32;

    public string CredentialEncryptionKey { get; set; } = "";
}

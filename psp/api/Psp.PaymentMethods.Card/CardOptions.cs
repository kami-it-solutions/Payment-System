using System.Text.RegularExpressions;

namespace Psp.PaymentMethods.Card;

public sealed partial class CardOptions
{
    public const string SectionName = "Card";
    public const int MinimumSecretLength = 64;

    public Uri? BankBaseAddress { get; set; }
    public string KeyId { get; set; } = "";
    public string Secret { get; set; } = "";

    public static bool IsValidKeyId(string keyId) => KeyIdPattern().IsMatch(keyId);

    [GeneratedRegex(@"^[A-Za-z0-9._-]{1,64}\z")]
    private static partial Regex KeyIdPattern();
}

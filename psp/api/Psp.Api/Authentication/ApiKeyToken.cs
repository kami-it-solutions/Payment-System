using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Psp.Api.Authentication;

internal static partial class ApiKeyToken
{
    public static bool TryParse(
        string? authorization, [NotNullWhen(true)] out string? keyId, [NotNullWhen(true)] out string? secret)
    {
        var match = authorization is null ? Match.Empty : TokenPattern().Match(authorization);
        keyId = match.Success ? match.Groups["keyId"].Value : null;
        secret = match.Success ? match.Groups["secret"].Value : null;

        return match.Success;
    }

    [GeneratedRegex(@"^Bearer psp_(?<keyId>[A-Za-z0-9-]{1,64})_(?<secret>[A-Za-z0-9]{16,256})\z")]
    private static partial Regex TokenPattern();
}

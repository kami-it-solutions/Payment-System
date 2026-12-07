using System.Security.Cryptography;
using System.Text;

namespace Bank.Api.Authentication;

internal static class ServiceKey
{
    private const string BearerPrefix = "Bearer ";

    public static bool TryReadBearer(string? authorization, out string key)
    {
        key = "";
        if (authorization is null || !authorization.StartsWith(BearerPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        key = authorization[BearerPrefix.Length..];
        return key.Length > 0;
    }

    // Hashing first gives both sides the same length, so the comparison time reveals nothing.
    public static bool Matches(string expected, string presented) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
            SHA256.HashData(Encoding.UTF8.GetBytes(presented)));
}

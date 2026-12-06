using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace Bank.Api.Authentication;

internal static class PspAuthentication
{
    public const string SchemeName = "PspSignature";
    public const string PolicyName = "Psp";
    public const string PspIdClaim = "psp_id";
    public const string KeyIdClaim = "key_id";

    public static IServiceCollection AddPspAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, PspSignatureAuthenticationHandler>(SchemeName, configureOptions: null);
        services.AddAuthorizationBuilder()
            .AddPolicy(PolicyName, policy => policy.AddAuthenticationSchemes(SchemeName).RequireAuthenticatedUser());

        return services;
    }

    public static Guid GetPspId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(PspIdClaim)!, CultureInfo.InvariantCulture);
}

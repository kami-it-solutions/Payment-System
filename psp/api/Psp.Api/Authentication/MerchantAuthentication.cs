using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace Psp.Api.Authentication;

internal static class MerchantAuthentication
{
    public const string SchemeName = "MerchantApiKey";
    public const string PolicyName = "Merchant";
    public const string MerchantIdClaim = "merchant_id";
    public const string KeyIdClaim = "key_id";

    public static IServiceCollection AddMerchantAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, MerchantApiKeyAuthenticationHandler>(SchemeName, configureOptions: null);
        services.AddAuthorizationBuilder()
            .AddPolicy(PolicyName, policy => policy.AddAuthenticationSchemes(SchemeName).RequireAuthenticatedUser());

        return services;
    }

    public static Guid GetMerchantId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(MerchantIdClaim)!, CultureInfo.InvariantCulture);
}

using Microsoft.AspNetCore.Authentication;

namespace Psp.Api.Authentication;

internal static class BankAuthentication
{
    public const string SchemeName = "BankSignature";
    public const string PolicyName = "Bank";
    public const string KeyIdClaim = "key_id";

    public static IServiceCollection AddBankAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, BankSignatureAuthenticationHandler>(SchemeName, configureOptions: null);
        services.AddAuthorizationBuilder()
            .AddPolicy(PolicyName, policy => policy.AddAuthenticationSchemes(SchemeName).RequireAuthenticatedUser());

        return services;
    }
}

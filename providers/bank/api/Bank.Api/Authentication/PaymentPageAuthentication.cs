using Microsoft.AspNetCore.Authentication;

namespace Bank.Api.Authentication;

internal static class PaymentPageAuthentication
{
    public const string SchemeName = "PaymentPageKey";
    public const string PolicyName = "PaymentPage";

    public static IServiceCollection AddPaymentPageAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, PaymentPageKeyAuthenticationHandler>(SchemeName, configureOptions: null);
        services.AddAuthorizationBuilder()
            .AddPolicy(PolicyName, policy => policy.AddAuthenticationSchemes(SchemeName).RequireAuthenticatedUser());

        return services;
    }
}

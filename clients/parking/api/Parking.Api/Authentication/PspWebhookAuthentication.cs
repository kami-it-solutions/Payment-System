using Microsoft.AspNetCore.Authentication;
using Parking.Infrastructure.Psp;

namespace Parking.Api.Authentication;

internal static class PspWebhookAuthentication
{
    public const string SchemeName = "PspWebhookSignature";
    public const string PolicyName = "PspWebhook";

    public static IServiceCollection AddPspWebhookAuthentication(this IServiceCollection services)
    {
        services.AddOptions<PspWebhookOptions>()
            .BindConfiguration(PspWebhookOptions.SectionName)
            .Validate(o => PspWebhookOptions.IsValidKeyId(o.KeyId), "PspWebhook:KeyId is missing or not a valid key id.")
            .Validate(o => o.Secret.Length >= PspWebhookOptions.MinimumSecretLength, "PspWebhook:Secret is missing or too short.")
            .ValidateOnStart();

        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, PspWebhookAuthenticationHandler>(SchemeName, configureOptions: null);
        services.AddAuthorizationBuilder()
            .AddPolicy(PolicyName, policy => policy.AddAuthenticationSchemes(SchemeName).RequireAuthenticatedUser());

        return services;
    }
}

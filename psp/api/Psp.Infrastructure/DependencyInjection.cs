using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Psp.Application;
using Psp.Application.Merchants;
using Psp.Infrastructure.Merchants;
using Psp.Infrastructure.Webhooks;

namespace Psp.Infrastructure;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddNpgsqlDbContext<PspDbContext>(
            "pspdb",
            configureDbContextOptions: options => options.UseSnakeCaseNamingConvention());
        builder.Services.AddScoped<IPspDbContext>(sp => sp.GetRequiredService<PspDbContext>());
        builder.Services.TryAddSingleton(TimeProvider.System);

        builder.Services.AddOptions<ApiKeyOptions>()
            .BindConfiguration(ApiKeyOptions.SectionName)
            .Validate(
                o => o.HashKey.Length >= ApiKeyOptions.MinimumKeyLength,
                "ApiKeys:HashKey is missing or too short.")
            .ValidateOnStart();

        builder.Services.AddSingleton<IApiKeyHasher, HmacApiKeyHasher>();

        builder.Services.AddOptions<WebhookKeysOptions>()
            .BindConfiguration(WebhookKeysOptions.SectionName)
            .Validate(
                o => o.EncryptionKey.Length >= WebhookKeysOptions.MinimumKeyLength,
                "Webhooks:EncryptionKey is missing or too short.")
            .ValidateOnStart();

        builder.Services.AddSingleton<IWebhookSecretProtector, AesGcmWebhookSecretProtector>();

        return builder;
    }

    public static IServiceCollection AddWebhookDelivery(this IServiceCollection services)
    {
        var client = services.AddHttpClient<WebhookDispatcher>(http => http.Timeout = TimeSpan.FromSeconds(10));

        // The outbox worker is the retry, so one send is one attempt.
#pragma warning disable EXTEXP0001
        client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

        services.AddHostedService<WebhookOutboxWorker>();

        return services;
    }
}

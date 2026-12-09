using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Parking.Application.Payments;

namespace Parking.Infrastructure.Psp;

public static class PspClientRegistration
{
    public static IServiceCollection AddPspClient(this IServiceCollection services)
    {
        services.AddOptions<PspOptions>()
            .BindConfiguration(PspOptions.SectionName)
            .Validate(o => o.BaseAddress is { IsAbsoluteUri: true }, "Psp:BaseAddress is missing or not absolute.")
            .Validate(o => PspOptions.IsValidApiKey(o.ApiKey), "Psp:ApiKey is missing or not a PSP API key.")
            .ValidateOnStart();

        var client = services.AddHttpClient<IPspClient, PspClient>((serviceProvider, http) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<PspOptions>>().Value;
            http.BaseAddress = options.BaseAddress;
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        });

        // The PSP deduplicates init on MERCHANT_ORDER_ID, so retrying the POST is safe.
#pragma warning disable EXTEXP0001
        client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
        client.AddStandardResilienceHandler(options =>
        {
            options.Retry.MaxRetryAttempts = 1;
            options.Retry.Delay = TimeSpan.FromSeconds(1);
            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(4);
            options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
        });

        return services;
    }
}

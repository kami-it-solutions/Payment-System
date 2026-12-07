using System.Net.Http.Headers;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

namespace Bank.PaymentPage.BankApi;

internal static class DependencyInjection
{
    public static IServiceCollection AddBankApiClient(this IServiceCollection services)
    {
        services.AddOptions<BankApiOptions>()
            .BindConfiguration(BankApiOptions.SectionName)
            .Validate(o => o.BaseAddress is { IsAbsoluteUri: true }, "BankApi:BaseAddress is missing or not absolute.")
            .Validate(
                o => o.ServiceKey.Length >= BankApiOptions.MinimumServiceKeyLength,
                "BankApi:ServiceKey is missing or too short.")
            .ValidateOnStart();

        var client = services.AddHttpClient<BankApiClient>((serviceProvider, http) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<BankApiOptions>>().Value;
            http.BaseAddress = options.BaseAddress;
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ServiceKey);
        });

#pragma warning disable EXTEXP0001
        client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
        client.AddStandardResilienceHandler(options => options.Retry.DisableForUnsafeHttpMethods());

        return services;
    }
}

using System.Net.Http.Headers;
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

        services.AddHttpClient<BankApiClient>((serviceProvider, http) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<BankApiOptions>>().Value;
            http.BaseAddress = options.BaseAddress;
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ServiceKey);
        });

        return services;
    }
}

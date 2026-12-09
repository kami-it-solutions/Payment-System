using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Psp.Application.Payments;
using Psp.Domain.PaymentMethods;
using Psp.PaymentMethods.Card.Bank;

namespace Psp.PaymentMethods.Card;

public static class DependencyInjection
{
    public static IServiceCollection AddCardPayments(this IServiceCollection services)
    {
        services.AddOptions<CardOptions>()
            .BindConfiguration(CardOptions.SectionName)
            .Validate(o => o.BankBaseAddress is { IsAbsoluteUri: true }, "Card:BankBaseAddress is missing or not absolute.")
            .Validate(o => CardOptions.IsValidKeyId(o.KeyId), "Card:KeyId is missing or not a valid key id.")
            .Validate(o => o.Secret.Length >= CardOptions.MinimumSecretLength, "Card:Secret is missing or too short.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddTransient<BankSignatureHandler>();

        var client = services.AddHttpClient<BankClient>((serviceProvider, http) =>
            http.BaseAddress = serviceProvider.GetRequiredService<IOptions<CardOptions>>().Value.BankBaseAddress);

        // The Bank deduplicates on MERCHANT_ID, STAN and PSP_TIMESTAMP, so retrying the POST is safe.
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
        client.AddHttpMessageHandler<BankSignatureHandler>();

        services.AddKeyedScoped<IPaymentMethodPlugin, CardPaymentPlugin>(PaymentMethodCodes.Card);
        services.AddScoped<BankPaymentResultHandler>();
        services.AddScoped<BankReturnHandler>();

        return services;
    }
}

using Bank.Application.Acquiring;

namespace Bank.Api.Acquiring;

internal static class PspResultNotifierRegistration
{
    public static IServiceCollection AddPspResultNotifier(this IServiceCollection services)
    {
        var client = services.AddHttpClient<IPspResultNotifier, PspResultNotifier>();

        // The notifier retries once by itself and signs every attempt with a fresh created time.
#pragma warning disable EXTEXP0001
        client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

        return services;
    }
}

using Bank.Application.Acquiring.CreatePaymentRequest;
using Microsoft.Extensions.DependencyInjection;

namespace Bank.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreatePaymentRequestHandler>();

        return services;
    }
}

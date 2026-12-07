using Bank.Application.Acquiring.CreatePaymentRequest;
using Bank.Application.Acquiring.GetPaymentPage;
using Microsoft.Extensions.DependencyInjection;

namespace Bank.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreatePaymentRequestHandler>();
        services.AddScoped<GetPaymentPageHandler>();

        return services;
    }
}

using Bank.Application.Acquiring.CreatePaymentRequest;
using Bank.Application.Acquiring.GetPaymentPage;
using Bank.Application.Acquiring.PayWithCard;
using Bank.Application.Issuing;
using Microsoft.Extensions.DependencyInjection;

namespace Bank.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CreatePaymentRequestHandler>();
        services.AddScoped<GetPaymentPageHandler>();
        services.AddScoped<PayWithCardHandler>();
        services.AddScoped<CardAuthorizer>();

        return services;
    }
}

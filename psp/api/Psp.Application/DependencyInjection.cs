using Microsoft.Extensions.DependencyInjection;
using Psp.Application.Checkout.GetCheckout;
using Psp.Application.Payments.StartPayment;
using Psp.Application.Transactions.InitiateTransaction;

namespace Psp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<InitiateTransactionHandler>();
        services.AddScoped<GetCheckoutHandler>();
        services.AddScoped<StartPaymentHandler>();

        return services;
    }
}

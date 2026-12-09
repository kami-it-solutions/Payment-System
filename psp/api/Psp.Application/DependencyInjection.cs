using Microsoft.Extensions.DependencyInjection;
using Psp.Application.Checkout.GetCheckout;
using Psp.Application.Payments.CompletePayment;
using Psp.Application.Payments.ReturnToMerchant;
using Psp.Application.Payments.StartPayment;
using Psp.Application.Transactions.ExpireTransaction;
using Psp.Application.Transactions.InitiateTransaction;

namespace Psp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<InitiateTransactionHandler>();
        services.AddScoped<GetCheckoutHandler>();
        services.AddScoped<StartPaymentHandler>();
        services.AddScoped<CompletePaymentHandler>();
        services.AddScoped<ReturnToMerchantHandler>();
        services.AddScoped<ExpireTransactionHandler>();
        services.AddSingleton(MerchantReturnTiming.Default);

        return services;
    }
}

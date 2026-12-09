using Microsoft.EntityFrameworkCore;
using Psp.Application;
using Psp.Domain.Merchants;
using Psp.Domain.PaymentMethods;
using Psp.Domain.Payments;
using Psp.Domain.Transactions;
using Psp.Domain.Webhooks;
using Psp.PaymentMethods.Card;

namespace Psp.Infrastructure;

public sealed class PspDbContext(DbContextOptions<PspDbContext> options)
    : DbContext(options), IPspDbContext
{
    private const int StatusMaxLength = 20;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(19, 4);

        configurationBuilder.Properties<ClientStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<MerchantStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<ApiKeyStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<MerchantPaymentMethodStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<TransactionStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<PaymentAttemptStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<WebhookOutboxStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder
            .ApplyConfigurationsFromAssembly(typeof(PspDbContext).Assembly)
            .ApplyCardPaymentModel();
}

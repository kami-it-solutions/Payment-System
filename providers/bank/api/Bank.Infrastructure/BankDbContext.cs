using Bank.Application;
using Bank.Domain.Acquiring;
using Bank.Domain.Issuing;
using Microsoft.EntityFrameworkCore;

namespace Bank.Infrastructure;

public sealed class BankDbContext(DbContextOptions<BankDbContext> options)
    : DbContext(options), IBankDbContext
{
    private const int StatusMaxLength = 20;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(19, 4);

        configurationBuilder.Properties<PspStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<PspCredentialStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<MerchantStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<PaymentRequestStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<CardBrand>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<CardStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
        configurationBuilder.Properties<ReservationStatus>().HaveConversion<string>().HaveMaxLength(StatusMaxLength);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BankDbContext).Assembly);
}

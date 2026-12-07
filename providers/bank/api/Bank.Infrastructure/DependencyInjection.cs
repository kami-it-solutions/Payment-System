using Bank.Application;
using Bank.Application.Acquiring;
using Bank.Application.Issuing;
using Bank.Infrastructure.Acquiring;
using Bank.Infrastructure.Issuing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Bank.Infrastructure;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddNpgsqlDbContext<BankDbContext>(
            "bankdb",
            configureDbContextOptions: options => options.UseSnakeCaseNamingConvention());
        builder.Services.AddScoped<IBankDbContext>(sp => sp.GetRequiredService<BankDbContext>());
        builder.Services.TryAddSingleton(TimeProvider.System);

        builder.Services.AddOptions<AcquiringKeysOptions>()
            .BindConfiguration(AcquiringKeysOptions.SectionName)
            .Validate(
                o => o.CredentialEncryptionKey.Length >= AcquiringKeysOptions.MinimumKeyLength,
                "Acquiring:CredentialEncryptionKey is missing or too short.");

        builder.Services.AddSingleton<IPspSecretProtector, AesGcmPspSecretProtector>();

        builder.Services.AddOptions<IssuingKeysOptions>()
            .BindConfiguration(IssuingKeysOptions.SectionName)
            .Validate(
                o => o.PanHashKey.Length >= IssuingKeysOptions.MinimumKeyLength,
                "Issuing:PanHashKey is missing or too short.")
            .Validate(
                o => o.SecurityCodeKey.Length >= IssuingKeysOptions.MinimumKeyLength,
                "Issuing:SecurityCodeKey is missing or too short.")
            .ValidateOnStart();

        builder.Services.AddSingleton<IPanHasher, HmacPanHasher>();
        builder.Services.AddSingleton<ISecurityCodeCalculator, HmacSecurityCodeCalculator>();

        return builder;
    }
}

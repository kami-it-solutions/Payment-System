using Bank.Application.Issuing;
using Bank.Infrastructure.Issuing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Bank.Infrastructure;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddNpgsqlDbContext<BankDbContext>(
            "bankdb",
            configureDbContextOptions: options => options.UseSnakeCaseNamingConvention());

        builder.Services.AddOptions<IssuingKeysOptions>()
            .BindConfiguration(IssuingKeysOptions.SectionName)
            .Validate(
                o => o.PanHashKey.Length >= IssuingKeysOptions.MinimumKeyLength,
                "Issuing:PanHashKey is missing or too short.")
            .Validate(
                o => o.SecurityCodeKey.Length >= IssuingKeysOptions.MinimumKeyLength,
                "Issuing:SecurityCodeKey is missing or too short.");

        builder.Services.AddSingleton<IPanHasher, HmacPanHasher>();
        builder.Services.AddSingleton<ISecurityCodeCalculator, HmacSecurityCodeCalculator>();

        return builder;
    }
}

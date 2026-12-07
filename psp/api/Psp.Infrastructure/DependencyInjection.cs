using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Psp.Application;
using Psp.Application.Merchants;
using Psp.Infrastructure.Merchants;

namespace Psp.Infrastructure;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddNpgsqlDbContext<PspDbContext>(
            "pspdb",
            configureDbContextOptions: options => options.UseSnakeCaseNamingConvention());
        builder.Services.AddScoped<IPspDbContext>(sp => sp.GetRequiredService<PspDbContext>());
        builder.Services.TryAddSingleton(TimeProvider.System);

        builder.Services.AddOptions<ApiKeyOptions>()
            .BindConfiguration(ApiKeyOptions.SectionName)
            .Validate(
                o => o.HashKey.Length >= ApiKeyOptions.MinimumKeyLength,
                "ApiKeys:HashKey is missing or too short.")
            .ValidateOnStart();

        builder.Services.AddSingleton<IApiKeyHasher, HmacApiKeyHasher>();

        return builder;
    }
}

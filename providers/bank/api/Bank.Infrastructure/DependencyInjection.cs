using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Bank.Infrastructure;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddNpgsqlDbContext<BankDbContext>(
            "bankdb",
            configureDbContextOptions: options => options.UseSnakeCaseNamingConvention());

        return builder;
    }
}

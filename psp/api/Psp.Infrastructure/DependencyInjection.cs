using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Psp.Infrastructure;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddNpgsqlDbContext<PspDbContext>(
            "pspdb",
            configureDbContextOptions: options => options.UseSnakeCaseNamingConvention());

        return builder;
    }
}

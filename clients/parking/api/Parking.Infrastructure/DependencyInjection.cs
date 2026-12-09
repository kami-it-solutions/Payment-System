using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Parking.Application;

namespace Parking.Infrastructure;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddNpgsqlDbContext<ParkingDbContext>(
            "parkingdb",
            configureDbContextOptions: options => options.UseSnakeCaseNamingConvention());
        builder.Services.AddScoped<IParkingDbContext>(sp => sp.GetRequiredService<ParkingDbContext>());
        builder.Services.TryAddSingleton(TimeProvider.System);

        return builder;
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Parking.Infrastructure;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddNpgsqlDbContext<ParkingDbContext>(
            "parkingdb",
            configureDbContextOptions: options => options.UseSnakeCaseNamingConvention());

        return builder;
    }
}

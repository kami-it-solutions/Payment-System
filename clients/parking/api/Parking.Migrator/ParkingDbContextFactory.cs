using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Parking.Infrastructure;

namespace Parking.Migrator;

// Used only by dotnet ef, which needs a context without the Aspire connection string.
public sealed class ParkingDbContextFactory : IDesignTimeDbContextFactory<ParkingDbContext>
{
    public ParkingDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ParkingDbContext>()
            .UseNpgsql("Host=localhost;Database=parkingdb")
            .UseSnakeCaseNamingConvention()
            .Options);
}

using Microsoft.EntityFrameworkCore;
using Parking.Application;
using Parking.Domain.Orders;
using Parking.Domain.Refunds;
using Parking.Domain.Sessions;
using Parking.Domain.Zones;

namespace Parking.Infrastructure;

public sealed class ParkingDbContext(DbContextOptions<ParkingDbContext> options)
    : DbContext(options), IParkingDbContext
{
    private const int EnumMaxLength = 20;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(19, 4);

        configurationBuilder.Properties<ZoneKind>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
        configurationBuilder.Properties<ZoneStatus>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
        configurationBuilder.Properties<OrderType>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
        configurationBuilder.Properties<OrderPricing>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
        configurationBuilder.Properties<OrderStatus>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
        configurationBuilder.Properties<SessionStatus>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
        configurationBuilder.Properties<RefundStatus>().HaveConversion<string>().HaveMaxLength(EnumMaxLength);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ParkingDbContext).Assembly);
}

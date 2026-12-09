using Microsoft.EntityFrameworkCore;
using Parking.Domain.Vehicles;
using Parking.Domain.Zones;
using Parking.Infrastructure;

namespace Parking.Migrator.Seeding;

internal sealed class DevelopmentSeeder(ParkingDbContext dbContext, TimeProvider timeProvider)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var existingCodes = await dbContext.Set<Zone>().Select(z => z.Code).ToListAsync(cancellationToken);

        foreach (var zone in SeedData.CreateZones(now))
        {
            if (!existingCodes.Contains(zone.Code))
            {
                dbContext.Add(zone);
            }
        }

        var existingVehicleIds = await dbContext.Set<Vehicle>().Select(v => v.Id).ToListAsync(cancellationToken);

        foreach (var vehicle in SeedData.CreateVehicles(now))
        {
            if (!existingVehicleIds.Contains(vehicle.Id))
            {
                dbContext.Add(vehicle);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

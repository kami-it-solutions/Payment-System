using Microsoft.EntityFrameworkCore;
using Parking.Domain.Zones;
using Parking.Infrastructure;

namespace Parking.Migrator.Seeding;

internal sealed class DevelopmentSeeder(ParkingDbContext dbContext, TimeProvider timeProvider)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var existingCodes = await dbContext.Set<Zone>().Select(z => z.Code).ToListAsync(cancellationToken);

        foreach (var zone in SeedData.CreateZones(timeProvider.GetUtcNow()))
        {
            if (!existingCodes.Contains(zone.Code))
            {
                dbContext.Add(zone);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

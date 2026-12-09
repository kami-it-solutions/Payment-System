using Microsoft.EntityFrameworkCore;
using Parking.Domain.Zones;

namespace Parking.Application.Zones.GetZoneDurations;

public sealed class GetZoneDurationsHandler(IParkingDbContext db, TimeProvider timeProvider)
{
    public async Task<ZoneQuote?> HandleAsync(Guid zoneId, CancellationToken cancellationToken)
    {
        var zone = await db.Set<Zone>().AsNoTracking()
            .Include(z => z.Tariffs)
            .SingleOrDefaultAsync(z => z.Id == zoneId && z.Status == ZoneStatus.Active, cancellationToken);

        return zone is null ? null : ZonePricing.Quote(zone, timeProvider.GetUtcNow());
    }
}

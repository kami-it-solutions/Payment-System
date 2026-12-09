using Microsoft.EntityFrameworkCore;
using Parking.Domain.Zones;

namespace Parking.Application.Zones.ListZones;

public sealed class ListZonesHandler(IParkingDbContext db)
{
    public Task<List<ZoneSummary>> HandleAsync(CancellationToken cancellationToken) =>
        db.Set<Zone>().AsNoTracking()
            .Where(z => z.Status == ZoneStatus.Active)
            .OrderBy(z => z.Name)
            .Select(z => new ZoneSummary(z.Id, z.Name, z.Kind, z.Currency))
            .ToListAsync(cancellationToken);
}

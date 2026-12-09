using Microsoft.EntityFrameworkCore;
using Parking.Domain.Vehicles;

namespace Parking.Application.Vehicles.ListVehicles;

public sealed class ListVehiclesHandler(IParkingDbContext db)
{
    public Task<List<VehicleSummary>> HandleAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Set<Vehicle>().AsNoTracking()
            .Where(v => v.UserId == userId)
            .OrderBy(v => v.CreatedAt)
            .ThenBy(v => v.Plate)
            .Select(v => new VehicleSummary(v.Id, v.Plate))
            .ToListAsync(cancellationToken);
}

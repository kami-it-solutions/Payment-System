using Microsoft.EntityFrameworkCore;
using Parking.Domain.Sessions;

namespace Parking.Application.Sessions;

// Until the expiry job exists, a session past its end is marked Expired whenever its plate and zone are checked.
public static class ActiveSessions
{
    public static async Task<bool> ExistsAsync(
        IParkingDbContext db, string plate, Guid zoneId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await db.Set<ParkingSession>()
            .Where(s => s.Plate == plate && s.ZoneId == zoneId && s.Status == SessionStatus.Active && s.EndsAt <= now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.Status, SessionStatus.Expired), cancellationToken);

        return await db.Set<ParkingSession>()
            .AnyAsync(s => s.Plate == plate && s.ZoneId == zoneId && s.Status == SessionStatus.Active, cancellationToken);
    }
}

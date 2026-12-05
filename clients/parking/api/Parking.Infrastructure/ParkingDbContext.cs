using Microsoft.EntityFrameworkCore;

namespace Parking.Infrastructure;

public sealed class ParkingDbContext(DbContextOptions<ParkingDbContext> options)
    : DbContext(options);

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Domain.Sessions;
using Parking.Domain.Vehicles;
using Parking.Domain.Zones;

namespace Parking.Infrastructure.Configurations;

internal sealed class ParkingSessionConfiguration : IEntityTypeConfiguration<ParkingSession>
{
    public void Configure(EntityTypeBuilder<ParkingSession> builder)
    {
        builder.ToTable("session", table =>
            table.HasCheckConstraint("ck_session_ends_after_start", "ends_at > starts_at"));

        builder.Property(s => s.Plate).HasMaxLength(16);

        builder.HasIndex(s => new { s.Plate, s.ZoneId })
            .IsUnique()
            .HasFilter("status = 'Active'");

        builder.HasOne<Zone>().WithMany().HasForeignKey(s => s.ZoneId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(s => s.VehicleId).OnDelete(DeleteBehavior.Restrict);
    }
}

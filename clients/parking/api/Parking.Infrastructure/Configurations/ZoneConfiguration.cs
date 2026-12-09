using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Domain.Zones;

namespace Parking.Infrastructure.Configurations;

internal sealed class ZoneConfiguration : IEntityTypeConfiguration<Zone>
{
    public void Configure(EntityTypeBuilder<Zone> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_zone_duration_step_positive", "duration_step_minutes > 0");
            table.HasCheckConstraint("ck_zone_min_duration", "min_duration_minutes >= duration_step_minutes");
            table.HasCheckConstraint(
                "ck_zone_max_duration", "max_duration_minutes IS NULL OR max_duration_minutes >= min_duration_minutes");
            table.HasCheckConstraint(
                "ck_zone_day_ticket_price_positive", "day_ticket_price IS NULL OR day_ticket_price > 0");
        });

        builder.Property(z => z.Code).HasMaxLength(32);
        builder.Property(z => z.Name).HasMaxLength(100);
        builder.Property(z => z.Currency).HasMaxLength(3).IsFixedLength();

        builder.HasIndex(z => z.Code).IsUnique();

        builder.HasMany(z => z.Tariffs).WithOne().HasForeignKey(t => t.ZoneId).OnDelete(DeleteBehavior.Restrict);
    }
}

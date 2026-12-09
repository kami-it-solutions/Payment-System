using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Domain.Zones;

namespace Parking.Infrastructure.Configurations;

internal sealed class ZoneTariffConfiguration : IEntityTypeConfiguration<ZoneTariff>
{
    public void Configure(EntityTypeBuilder<ZoneTariff> builder) =>
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_zone_tariff_days_of_week", "days_of_week BETWEEN 1 AND 127");
            table.HasCheckConstraint("ck_zone_tariff_time_range", "start_time < end_time");
            table.HasCheckConstraint("ck_zone_tariff_price_positive", "price_per_hour > 0");
        });
}

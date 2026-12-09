using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Domain.Orders;
using Parking.Domain.Sessions;
using Parking.Domain.Vehicles;
using Parking.Domain.Zones;

namespace Parking.Infrastructure.Configurations;

internal sealed class ParkingOrderConfiguration : IEntityTypeConfiguration<ParkingOrder>
{
    public void Configure(EntityTypeBuilder<ParkingOrder> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_parking_order_duration_positive", "duration_minutes > 0");
            table.HasCheckConstraint("ck_parking_order_amount_positive", "amount > 0");
        });

        builder.Property(o => o.Plate).HasMaxLength(16);
        builder.Property(o => o.MerchantOrderId).HasMaxLength(64);
        builder.Property(o => o.IdempotencyKey).HasMaxLength(64);
        builder.Property(o => o.CheckoutUrl).HasMaxLength(2048);
        builder.Property(o => o.GlobalTransactionId).HasMaxLength(64);

        builder.ComplexProperty(o => o.Amount, money =>
        {
            money.Property(m => m.Amount).HasColumnName("amount");
            money.Property(m => m.Currency).HasColumnName("currency").HasMaxLength(3).IsFixedLength();
        });

        builder.HasIndex(o => o.MerchantOrderId).IsUnique();
        builder.HasIndex(o => new { o.UserId, o.IdempotencyKey }).IsUnique();
        builder.HasIndex(o => new { o.Plate, o.ZoneId })
            .IsUnique()
            .HasFilter("status = 'Pending' AND type = 'NewSession'");

        builder.HasOne<Zone>().WithMany().HasForeignKey(o => o.ZoneId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(o => o.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ParkingSession>().WithMany().HasForeignKey(o => o.SessionId).OnDelete(DeleteBehavior.Restrict);
    }
}

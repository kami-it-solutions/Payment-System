using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parking.Domain.Orders;
using Parking.Domain.Refunds;

namespace Parking.Infrastructure.Configurations;

internal sealed class RefundConfiguration : IEntityTypeConfiguration<Refund>
{
    public void Configure(EntityTypeBuilder<Refund> builder)
    {
        builder.ToTable("refund");

        builder.Property(r => r.Reason).HasMaxLength(32);

        builder.HasIndex(r => r.OrderId).IsUnique();

        builder.HasOne<ParkingOrder>().WithOne().HasForeignKey<Refund>(r => r.OrderId).OnDelete(DeleteBehavior.Restrict);
    }
}

using Bank.Domain.Acquiring;
using Bank.Domain.Issuing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Infrastructure.Configurations;

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.Property(r => r.Currency).HasMaxLength(3).IsFixedLength();
        builder.Property(r => r.OriginalCurrency).HasMaxLength(3).IsFixedLength();

        builder.HasIndex(r => r.PaymentRequestId).IsUnique();

        builder.HasOne<PaymentRequest>().WithMany().HasForeignKey(r => r.PaymentRequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany().HasForeignKey(r => r.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

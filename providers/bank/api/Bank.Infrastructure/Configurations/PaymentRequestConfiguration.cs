using Bank.Domain.Acquiring;
using Bank.Domain.Issuing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Infrastructure.Configurations;

internal sealed class PaymentRequestConfiguration : IEntityTypeConfiguration<PaymentRequest>
{
    public void Configure(EntityTypeBuilder<PaymentRequest> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("ck_payment_request_amount_positive", "amount > 0"));

        builder.Property(p => p.Stan).HasMaxLength(6).IsFixedLength();
        builder.Property(p => p.MerchantDisplayName).HasMaxLength(200);
        builder.Property(p => p.ResultCode).HasMaxLength(50);

        builder.ComplexProperty(p => p.Amount, money =>
        {
            money.Property(m => m.Amount).HasColumnName("amount");
            money.Property(m => m.Currency).HasColumnName("currency").HasMaxLength(3).IsFixedLength();
        });

        builder.HasIndex(p => new { p.MerchantId, p.Stan, p.PspTimestamp }).IsUnique();
        builder.HasIndex(p => p.GlobalTransactionId).IsUnique();

        builder.HasOne<Merchant>().WithMany().HasForeignKey(p => p.MerchantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Card>().WithMany().HasForeignKey(p => p.CardId).OnDelete(DeleteBehavior.Restrict);
    }
}

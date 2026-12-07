using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Psp.Domain.Merchants;
using Psp.Domain.Transactions;

namespace Psp.Infrastructure.Configurations;

internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("ck_transaction_amount_positive", "amount > 0"));

        builder.Property(t => t.MerchantOrderId).HasMaxLength(64);

        builder.ComplexProperty(t => t.Amount, money =>
        {
            money.Property(m => m.Amount).HasColumnName("amount");
            money.Property(m => m.Currency).HasColumnName("currency").HasMaxLength(3).IsFixedLength();
        });

        builder.HasIndex(t => new { t.MerchantId, t.MerchantOrderId }).IsUnique();

        builder.HasOne<Merchant>().WithMany().HasForeignKey(t => t.MerchantId).OnDelete(DeleteBehavior.Restrict);
    }
}

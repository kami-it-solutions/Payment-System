using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Psp.Domain.Merchants;

namespace Psp.PaymentMethods.Card.Configurations;

internal sealed class CardMerchantConfigConfiguration : IEntityTypeConfiguration<CardMerchantConfig>
{
    public void Configure(EntityTypeBuilder<CardMerchantConfig> builder)
    {
        builder.HasKey(c => c.MerchantId);

        builder.Property(c => c.BankMerchantId).HasMaxLength(32);

        builder.HasOne<Merchant>().WithOne().HasForeignKey<CardMerchantConfig>(c => c.MerchantId).OnDelete(DeleteBehavior.Restrict);
    }
}

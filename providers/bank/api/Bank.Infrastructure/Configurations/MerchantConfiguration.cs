using Bank.Domain.Acquiring;
using Bank.Domain.Issuing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Infrastructure.Configurations;

internal sealed class MerchantConfiguration : IEntityTypeConfiguration<Merchant>
{
    public void Configure(EntityTypeBuilder<Merchant> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.MerchantId).HasMaxLength(32);
        builder.Property(m => m.Name).HasMaxLength(200);

        builder.HasIndex(m => m.MerchantId).IsUnique();
        builder.HasIndex(m => m.AccountId).IsUnique();

        builder.HasOne<Psp>().WithMany().HasForeignKey(m => m.PspId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany().HasForeignKey(m => m.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

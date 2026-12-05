using Bank.Domain.Issuing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Infrastructure.Configurations;

internal sealed class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> builder)
    {
        builder.Property(c => c.PanFirst6).HasMaxLength(6).IsFixedLength();
        builder.Property(c => c.PanLast4).HasMaxLength(4).IsFixedLength();
        builder.Property(c => c.HolderName).HasMaxLength(100);

        builder.HasIndex(c => c.PanHash).IsUnique();

        builder.HasOne<Account>().WithMany().HasForeignKey(c => c.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

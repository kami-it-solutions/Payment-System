using Bank.Domain.Acquiring;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Infrastructure.Configurations;

internal sealed class PspCredentialConfiguration : IEntityTypeConfiguration<PspCredential>
{
    public void Configure(EntityTypeBuilder<PspCredential> builder)
    {
        builder.Property(c => c.KeyId).HasMaxLength(64);

        builder.HasIndex(c => c.KeyId).IsUnique();

        builder.HasOne<Psp>().WithMany().HasForeignKey(c => c.PspId).OnDelete(DeleteBehavior.Restrict);
    }
}

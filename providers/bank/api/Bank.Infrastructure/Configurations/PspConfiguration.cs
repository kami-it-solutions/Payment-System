using Bank.Domain.Acquiring;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Infrastructure.Configurations;

internal sealed class PspConfiguration : IEntityTypeConfiguration<Psp>
{
    public void Configure(EntityTypeBuilder<Psp> builder)
    {
        builder.Property(p => p.Name).HasMaxLength(100);
        builder.Property(p => p.CallbackUrl).HasMaxLength(2048);
        builder.Property(p => p.ReturnUrl).HasMaxLength(2048);
    }
}

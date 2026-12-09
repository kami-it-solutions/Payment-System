using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Psp.Domain.Merchants;

namespace Psp.Infrastructure.Configurations;

internal sealed class MerchantConfiguration : IEntityTypeConfiguration<Merchant>
{
    public void Configure(EntityTypeBuilder<Merchant> builder)
    {
        builder.Property(m => m.DisplayName).HasMaxLength(200);
        builder.Property(m => m.SuccessUrl).HasMaxLength(2048);
        builder.Property(m => m.FailedUrl).HasMaxLength(2048);
        builder.Property(m => m.ErrorUrl).HasMaxLength(2048);
        builder.Property(m => m.WebhookUrl).HasMaxLength(2048);
        builder.Property(m => m.WebhookKeyId).HasMaxLength(64);

        builder.HasOne<Client>().WithMany().HasForeignKey(m => m.ClientId).OnDelete(DeleteBehavior.Restrict);
    }
}

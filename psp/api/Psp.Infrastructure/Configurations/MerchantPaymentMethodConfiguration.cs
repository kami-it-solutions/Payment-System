using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Psp.Domain.Merchants;
using Psp.Domain.PaymentMethods;

namespace Psp.Infrastructure.Configurations;

internal sealed class MerchantPaymentMethodConfiguration : IEntityTypeConfiguration<MerchantPaymentMethod>
{
    public void Configure(EntityTypeBuilder<MerchantPaymentMethod> builder)
    {
        builder.HasKey(m => new { m.MerchantId, m.PaymentMethodId });

        builder.HasOne<Merchant>().WithMany().HasForeignKey(m => m.MerchantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PaymentMethod>().WithMany().HasForeignKey(m => m.PaymentMethodId).OnDelete(DeleteBehavior.Restrict);
    }
}

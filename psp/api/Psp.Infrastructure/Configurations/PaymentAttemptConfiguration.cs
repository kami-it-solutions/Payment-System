using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Psp.Domain.PaymentMethods;
using Psp.Domain.Payments;
using Psp.Domain.Transactions;

namespace Psp.Infrastructure.Configurations;

internal sealed class PaymentAttemptConfiguration : IEntityTypeConfiguration<PaymentAttempt>
{
    public void Configure(EntityTypeBuilder<PaymentAttempt> builder)
    {
        builder.Property(a => a.RedirectUrl).HasMaxLength(2048);

        builder.HasOne<Transaction>().WithOne().HasForeignKey<PaymentAttempt>(a => a.TransactionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PaymentMethod>().WithMany().HasForeignKey(a => a.PaymentMethodId).OnDelete(DeleteBehavior.Restrict);
    }
}

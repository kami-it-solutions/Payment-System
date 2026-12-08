using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Psp.Domain.Payments;

namespace Psp.PaymentMethods.Card.Configurations;

internal sealed class CardPaymentConfiguration : IEntityTypeConfiguration<CardPayment>
{
    public void Configure(EntityTypeBuilder<CardPayment> builder)
    {
        builder.HasKey(p => p.PaymentAttemptId);

        builder.Property(p => p.BankMerchantId).HasMaxLength(32);
        builder.Property(p => p.Stan).HasMaxLength(6).IsFixedLength();

        builder.HasIndex(p => new { p.BankMerchantId, p.Stan, p.PspTimestamp }).IsUnique();
        builder.HasIndex(p => p.PaymentId).IsUnique();

        builder.HasOne<PaymentAttempt>().WithOne().HasForeignKey<CardPayment>(p => p.PaymentAttemptId).OnDelete(DeleteBehavior.Restrict);
    }
}

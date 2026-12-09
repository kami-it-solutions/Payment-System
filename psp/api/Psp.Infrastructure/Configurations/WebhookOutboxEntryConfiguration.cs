using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Psp.Domain.Merchants;
using Psp.Domain.Transactions;
using Psp.Domain.Webhooks;

namespace Psp.Infrastructure.Configurations;

internal sealed class WebhookOutboxEntryConfiguration : IEntityTypeConfiguration<WebhookOutboxEntry>
{
    public void Configure(EntityTypeBuilder<WebhookOutboxEntry> builder)
    {
        builder.ToTable("webhook_outbox");

        builder.Property(e => e.Payload).HasColumnType("jsonb");
        builder.Property(e => e.LastError).HasMaxLength(500);

        builder.HasIndex(e => new { e.TransactionId, e.EventType }).IsUnique();
        builder.HasIndex(e => e.NextAttemptAt).HasFilter("status = 'Pending'");

        builder.HasOne<Merchant>().WithMany().HasForeignKey(e => e.MerchantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Transaction>().WithMany().HasForeignKey(e => e.TransactionId).OnDelete(DeleteBehavior.Restrict);
    }
}

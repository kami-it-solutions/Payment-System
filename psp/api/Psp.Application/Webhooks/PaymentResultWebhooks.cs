using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Psp.Domain.Merchants;
using Psp.Domain.Transactions;
using Psp.Domain.Webhooks;

namespace Psp.Application.Webhooks;

// Call it inside the database transaction that saved the final status.
internal static class PaymentResultWebhooks
{
    public static async Task AddAsync(
        IPspDbContext db,
        Transaction transaction,
        TransactionStatus finalStatus,
        string? resultCode,
        string? globalTransactionId,
        DateTimeOffset? paidAt,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var hasWebhook = await db.Set<Merchant>()
            .AnyAsync(m => m.Id == transaction.MerchantId && m.WebhookUrl != null, cancellationToken);
        if (!hasWebhook)
        {
            return;
        }

        var eventId = Guid.CreateVersion7(now);
        var body = new PaymentResultWebhookBody(
            eventId,
            transaction.MerchantOrderId,
            transaction.Id,
            finalStatus.ToString(),
            resultCode,
            transaction.Amount.FormatAmount(),
            transaction.Amount.Currency,
            globalTransactionId,
            paidAt,
            now);

        db.Set<WebhookOutboxEntry>().Add(WebhookOutboxEntry.Create(
            eventId,
            transaction.MerchantId,
            transaction.Id,
            finalStatus,
            JsonSerializer.Serialize(body, JsonSerializerOptions.Web),
            now));
        await db.SaveChangesAsync(cancellationToken);
    }
}

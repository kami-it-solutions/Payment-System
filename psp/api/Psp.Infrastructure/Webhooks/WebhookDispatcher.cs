using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Psp.Application.Merchants;
using Psp.Application.Signing;
using Psp.Domain.Merchants;
using Psp.Domain.Webhooks;

namespace Psp.Infrastructure.Webhooks;

// Claims due rows with a short lease, sends with no database transaction open and saves each result afterwards.
// Rows of a worker that stops mid-batch come back after the lease. Parking applies a repeated webhook once.
internal sealed partial class WebhookDispatcher(
    HttpClient http,
    PspDbContext db,
    IWebhookSecretProtector secretProtector,
    TimeProvider timeProvider,
    ILogger<WebhookDispatcher> logger)
{
    public const int BatchSize = 20;
    public static readonly TimeSpan Lease = TimeSpan.FromMinutes(1);

    private const int MaxParallelSends = 8;
    private const int MaxErrorLength = 500;

    public async Task<int> DeliverDueAsync(CancellationToken cancellationToken)
    {
        var entries = await ClaimAsync(timeProvider.GetUtcNow(), cancellationToken);
        if (entries.Count == 0)
        {
            return 0;
        }

        var merchantIds = entries.Select(e => e.MerchantId).Distinct().ToList();
        var merchants = await db.Set<Merchant>().AsNoTracking()
            .Where(m => merchantIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, cancellationToken);

        var errors = new ConcurrentDictionary<Guid, string?>();
        await Parallel.ForEachAsync(
            entries,
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelSends, CancellationToken = cancellationToken },
            async (entry, token) => errors[entry.Id] = await SendAsync(entry, merchants.GetValueOrDefault(entry.MerchantId), token));

        foreach (var entry in entries)
        {
            await SaveResultAsync(entry, errors[entry.Id], cancellationToken);
        }

        return entries.Count;
    }

    private Task<List<WebhookOutboxEntry>> ClaimAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var leaseEnd = now + Lease;
        return db.Set<WebhookOutboxEntry>()
            .FromSql($"""
                UPDATE webhook_outbox SET next_attempt_at = {leaseEnd}
                WHERE id IN (
                    SELECT id FROM webhook_outbox
                    WHERE status = 'Pending' AND next_attempt_at <= {now}
                    ORDER BY next_attempt_at
                    LIMIT {BatchSize}
                    FOR UPDATE SKIP LOCKED)
                RETURNING *
                """)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    // Returns null when the merchant answered 2xx, otherwise what went wrong.
    private async Task<string?> SendAsync(WebhookOutboxEntry entry, Merchant? merchant, CancellationToken cancellationToken)
    {
        if (merchant is not { WebhookUrl: { } url, WebhookKeyId: { } keyId, WebhookSecret: { } protectedSecret })
        {
            return "The merchant has no webhook settings.";
        }

        var webhookUrl = new Uri(url);
        var body = Encoding.UTF8.GetBytes(entry.Payload);
        var headers = MessageSignature.Create(
            HttpMethod.Post.Method,
            webhookUrl,
            body,
            timeProvider.GetUtcNow().ToUnixTimeSeconds(),
            keyId,
            secretProtector.Unprotect(keyId, protectedSecret));

        using var request = new HttpRequestMessage(HttpMethod.Post, webhookUrl) { Content = new ByteArrayContent(body) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        request.Headers.TryAddWithoutValidation(MessageSignature.ContentDigestHeader, headers.ContentDigest);
        request.Headers.TryAddWithoutValidation(MessageSignature.SignatureInputHeader, headers.SignatureInput);
        request.Headers.TryAddWithoutValidation(MessageSignature.SignatureHeader, headers.Signature);

        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode ? null : $"The merchant answered {(int)response.StatusCode}.";
        }
        catch (HttpRequestException exception)
        {
            return exception.Message;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return "The merchant did not answer in time.";
        }
    }

    private async Task SaveResultAsync(WebhookOutboxEntry entry, string? error, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var attempts = entry.AttemptCount + 1;
        var row = db.Set<WebhookOutboxEntry>()
            .Where(e => e.Id == entry.Id && e.Status == WebhookOutboxStatus.Pending);

        if (error is null)
        {
            await row.ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(e => e.Status, WebhookOutboxStatus.Delivered)
                    .SetProperty(e => e.AttemptCount, attempts)
                    .SetProperty(e => e.DeliveredAt, now)
                    .SetProperty(e => e.LastError, (string?)null),
                cancellationToken);
            LogDelivered(logger, entry.Id, entry.TransactionId, attempts);
            return;
        }

        var nextAttemptAt = WebhookRetrySchedule.NextAttemptAt(entry.CreatedAt, attempts, now);
        var status = nextAttemptAt is null ? WebhookOutboxStatus.Failed : WebhookOutboxStatus.Pending;
        var lastError = error.Length > MaxErrorLength ? error[..MaxErrorLength] : error;

        await row.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(e => e.Status, status)
                .SetProperty(e => e.AttemptCount, attempts)
                .SetProperty(e => e.NextAttemptAt, nextAttemptAt ?? now)
                .SetProperty(e => e.LastError, lastError),
            cancellationToken);

        if (nextAttemptAt is null)
        {
            LogGaveUp(logger, entry.Id, entry.TransactionId, attempts, lastError);
        }
        else
        {
            LogWillRetry(logger, entry.Id, entry.TransactionId, attempts, nextAttemptAt.Value, lastError);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Webhook {EventId} for transaction {TransactionId} was delivered on attempt {Attempt}.")]
    private static partial void LogDelivered(ILogger logger, Guid eventId, Guid transactionId, int attempt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Webhook {EventId} for transaction {TransactionId} failed on attempt {Attempt} and is retried at {NextAttemptAt}: {Error}")]
    private static partial void LogWillRetry(
        ILogger logger, Guid eventId, Guid transactionId, int attempt, DateTimeOffset nextAttemptAt, string error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Webhook {EventId} for transaction {TransactionId} failed after {Attempt} attempts and is no longer retried: {Error}")]
    private static partial void LogGaveUp(ILogger logger, Guid eventId, Guid transactionId, int attempt, string error);
}

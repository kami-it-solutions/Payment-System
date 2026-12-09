using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Psp.Application.Signing;
using Psp.Domain.Transactions;
using Psp.Domain.Webhooks;
using Psp.Infrastructure.Webhooks;

namespace Psp.IntegrationTests;

// Uses times long before the rows other test classes queue with the real clock, so it never claims theirs.
public sealed class WebhookDispatcherTests(PostgresFixture database)
{
    private static readonly DateTimeOffset _monday = new(2025, 6, 2, 8, 0, 0, TimeSpan.Zero);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DeliveredWebhookIsSignedAndMarkedDelivered()
    {
        var now = _monday;
        var entryId = Assert.Single(await QueueAsync(now, 1));
        var merchant = new StubMerchant();

        await DispatchAsync(merchant, now);

        var received = Assert.Single(ReceivedFor(merchant, entryId));
        var request = new SignedRequest(
            "POST", received.Path, "?", received.Body, received.ContentDigest, received.SignatureInput, received.Signature);
        Assert.Equal(
            SignatureCheck.Valid,
            MessageSignature.Verify(request, now, TestMerchant.WebhookKeyId, Encoding.UTF8.GetBytes(TestMerchant.WebhookSecret)));
        var entry = await LoadAsync(entryId);
        Assert.Equal(WebhookOutboxStatus.Delivered, entry.Status);
        Assert.Equal(1, entry.AttemptCount);
        Assert.Equal(now, entry.DeliveredAt);
        Assert.Null(entry.LastError);
    }

    [Fact]
    public async Task FailedWebhookIsRetriedOnSchedule()
    {
        var now = _monday.AddDays(1);
        var entryId = Assert.Single(await QueueAsync(now, 1));
        var merchant = new StubMerchant { Answer = HttpStatusCode.ServiceUnavailable };

        await DispatchAsync(merchant, now);
        var failed = await LoadAsync(entryId);
        await DispatchAsync(merchant, now.AddSeconds(29));
        merchant.Answer = HttpStatusCode.OK;
        await DispatchAsync(merchant, now.AddSeconds(31));

        Assert.Equal(WebhookOutboxStatus.Pending, failed.Status);
        Assert.Equal(1, failed.AttemptCount);
        Assert.Equal(now.AddSeconds(30), failed.NextAttemptAt);
        Assert.Contains("503", failed.LastError, StringComparison.Ordinal);
        Assert.Equal(2, ReceivedFor(merchant, entryId).Count);
        var delivered = await LoadAsync(entryId);
        Assert.Equal(WebhookOutboxStatus.Delivered, delivered.Status);
        Assert.Equal(2, delivered.AttemptCount);
    }

    [Fact]
    public async Task UnreachableMerchantIsRetried()
    {
        var now = _monday.AddDays(2);
        var entryId = Assert.Single(await QueueAsync(now, 1));

        await DispatchAsync(new StubMerchant { Unreachable = true }, now);

        var entry = await LoadAsync(entryId);
        Assert.Equal(WebhookOutboxStatus.Pending, entry.Status);
        Assert.Equal(now.AddSeconds(30), entry.NextAttemptAt);
        Assert.Equal("Connection refused.", entry.LastError);
    }

    [Fact]
    public async Task WebhookIsGivenUpOneDayAfterItWasQueued()
    {
        var queuedAt = _monday.AddDays(3);
        var entryId = Assert.Single(await QueueAsync(queuedAt, 1));
        var lastTry = queuedAt.AddDays(1).AddSeconds(-15);

        await DispatchAsync(new StubMerchant { Answer = HttpStatusCode.InternalServerError }, lastTry);

        var entry = await LoadAsync(entryId);
        Assert.Equal(WebhookOutboxStatus.Failed, entry.Status);
        Assert.Equal(1, entry.AttemptCount);
    }

    [Fact]
    public async Task TwoWorkersNeverSendTheSameRow()
    {
        var now = _monday.AddDays(5);
        var entryIds = await QueueAsync(now, 6);
        var merchant = new StubMerchant();

        await Task.WhenAll(DispatchAsync(merchant, now), DispatchAsync(merchant, now));

        foreach (var entryId in entryIds)
        {
            Assert.Single(ReceivedFor(merchant, entryId));
            Assert.Equal(WebhookOutboxStatus.Delivered, (await LoadAsync(entryId)).Status);
        }
    }

    private async Task<List<Guid>> QueueAsync(DateTimeOffset now, int count)
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var entryIds = new List<Guid>();

        await using var db = database.CreateContext();
        for (var i = 0; i < count; i++)
        {
            var transactionId = (await merchant.InitiateAsync(Guid.NewGuid().ToString(), 60m)).TransactionId;
            var entryId = Guid.CreateVersion7(now);
            var payload = JsonSerializer.Serialize(new { eventId = entryId, transactionId }, JsonSerializerOptions.Web);
            db.Add(WebhookOutboxEntry.Create(entryId, merchant.MerchantId, transactionId, TransactionStatus.Succeeded, payload, now));
            entryIds.Add(entryId);
        }

        await db.SaveChangesAsync(CancellationToken);
        return entryIds;
    }

    private async Task DispatchAsync(StubMerchant merchant, DateTimeOffset now)
    {
        await using var db = database.CreateContext();
        using var http = new HttpClient(merchant, disposeHandler: false);
        var dispatcher = new WebhookDispatcher(
            http, db, TestMerchant.WebhookSecretProtector, new FixedTimeProvider(now), NullLogger<WebhookDispatcher>.Instance);

        await dispatcher.DeliverDueAsync(CancellationToken);
    }

    private static List<ReceivedWebhook> ReceivedFor(StubMerchant merchant, Guid entryId) =>
        merchant.Received
            .Where(r => JsonDocument.Parse(r.Body).RootElement.GetProperty("eventId").GetGuid() == entryId)
            .ToList();

    private async Task<WebhookOutboxEntry> LoadAsync(Guid entryId)
    {
        await using var db = database.CreateContext();
        return await db.Set<WebhookOutboxEntry>().AsNoTracking().SingleAsync(e => e.Id == entryId, CancellationToken);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

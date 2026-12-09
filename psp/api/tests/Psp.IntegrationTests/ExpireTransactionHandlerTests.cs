using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Psp.Application.Payments.ReturnToMerchant;
using Psp.Application.Transactions.ExpireTransaction;
using Psp.Application.Webhooks;
using Psp.Domain.Transactions;
using Psp.Domain.Webhooks;

namespace Psp.IntegrationTests;

public sealed class ExpireTransactionHandlerTests(PostgresFixture database)
{
    private static readonly TimeSpan _afterExpiry = Transaction.Lifetime + TimeSpan.FromMinutes(1);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UnusedTransactionPastItsExpiryBecomesExpiredWithAWebhook()
    {
        var (_, transactionId) = await InitiateAsync();

        Assert.True(await ExpireAsync(transactionId, _afterExpiry));

        var transaction = await LoadAsync(transactionId);
        Assert.Equal(TransactionStatus.Expired, transaction.Status);
        Assert.NotNull(transaction.CompletedAt);
        var entry = Assert.Single(await LoadOutboxAsync(transactionId));
        Assert.Equal(TransactionStatus.Expired, entry.EventType);
        var body = JsonSerializer.Deserialize<PaymentResultWebhookBody>(entry.Payload, JsonSerializerOptions.Web)!;
        Assert.Equal("Expired", body.Status);
        Assert.Null(body.ResultCode);
        Assert.Null(body.GlobalTransactionId);
        Assert.Null(body.PaidAt);
    }

    [Fact]
    public async Task SecondCallQueuesNoSecondWebhook()
    {
        var (_, transactionId) = await InitiateAsync();

        Assert.True(await ExpireAsync(transactionId, _afterExpiry));
        Assert.False(await ExpireAsync(transactionId, _afterExpiry));

        Assert.Single(await LoadOutboxAsync(transactionId));
    }

    [Fact]
    public async Task OpenTransactionStaysInitiated()
    {
        var (_, transactionId) = await InitiateAsync();

        Assert.False(await ExpireAsync(transactionId, TimeSpan.Zero));

        Assert.Equal(TransactionStatus.Initiated, (await LoadAsync(transactionId)).Status);
        Assert.Empty(await LoadOutboxAsync(transactionId));
    }

    [Fact]
    public async Task UsedTransactionIsNotExpired()
    {
        var (_, transactionId) = await InitiateAsync();
        await CardCheckout.StartAsync(database, transactionId);

        Assert.False(await ExpireAsync(transactionId, _afterExpiry));

        Assert.Equal(TransactionStatus.Processing, (await LoadAsync(transactionId)).Status);
    }

    [Fact]
    public async Task ExpiredTransactionReturnsToTheFailedUrl()
    {
        var (merchantOrderId, transactionId) = await InitiateAsync();
        await ExpireAsync(transactionId, _afterExpiry);

        await using var db = database.CreateContext();
        var merchantReturn = await new ReturnToMerchantHandler(db, TimeProvider.System, MerchantReturnTiming.Default)
            .HandleAsync(transactionId, CancellationToken);

        Assert.Equal(new MerchantReturn(TestMerchant.FailedUrl, merchantOrderId, MerchantReturnStatus.Expired), merchantReturn);
    }

    private async Task<(string MerchantOrderId, Guid TransactionId)> InitiateAsync()
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var merchantOrderId = Guid.NewGuid().ToString();
        return (merchantOrderId, (await merchant.InitiateAsync(merchantOrderId, 60m)).TransactionId);
    }

    private async Task<bool> ExpireAsync(Guid transactionId, TimeSpan timeFromNow)
    {
        await using var db = database.CreateContext();
        var handler = new ExpireTransactionHandler(db, new FixedTimeProvider(DateTimeOffset.UtcNow + timeFromNow));
        return await handler.HandleAsync(transactionId, CancellationToken);
    }

    private async Task<Transaction> LoadAsync(Guid transactionId)
    {
        await using var db = database.CreateContext();
        return await db.Set<Transaction>().AsNoTracking().SingleAsync(t => t.Id == transactionId, CancellationToken);
    }

    private async Task<List<WebhookOutboxEntry>> LoadOutboxAsync(Guid transactionId)
    {
        await using var db = database.CreateContext();
        return await db.Set<WebhookOutboxEntry>().AsNoTracking()
            .Where(e => e.TransactionId == transactionId)
            .ToListAsync(CancellationToken);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

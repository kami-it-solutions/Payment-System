using Microsoft.EntityFrameworkCore;
using Psp.Application.Transactions.InitiateTransaction;
using Psp.Domain.Common;
using Psp.Domain.Transactions;

namespace Psp.IntegrationTests;

public sealed class InitiateTransactionHandlerTests(PostgresFixture database)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NewOrderIsInitiatedForFifteenMinutes()
    {
        var merchant = await TestMerchant.SeedAsync(database);

        var result = await merchant.InitiateAsync("order-1", 60m);

        Assert.Equal(InitiateTransactionOutcome.Created, result.Outcome);
        await using var db = database.CreateContext();
        var transaction = await db.Set<Transaction>().SingleAsync(t => t.Id == result.TransactionId, CancellationToken);
        Assert.Equal(TransactionStatus.Initiated, transaction.Status);
        Assert.Equal(Money.Create(60m, "RSD"), transaction.Amount);
        Assert.Equal(transaction.CreatedAt + Transaction.Lifetime, transaction.ExpiresAt);
    }

    [Fact]
    public async Task SameOrderWithTheSameTermsReturnsTheSameTransaction()
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var first = await merchant.InitiateAsync("order-1", 60m);

        var second = await merchant.InitiateAsync("order-1", 60m);

        Assert.Equal(InitiateTransactionOutcome.AlreadyExists, second.Outcome);
        Assert.Equal(first.TransactionId, second.TransactionId);
        Assert.Equal(1, await CountAsync(merchant));
    }

    [Fact]
    public async Task SameOrderWithAnotherAmountIsAConflict()
    {
        var merchant = await TestMerchant.SeedAsync(database);
        await merchant.InitiateAsync("order-1", 60m);

        var result = await merchant.InitiateAsync("order-1", 90m);

        Assert.Equal(InitiateTransactionOutcome.IdempotencyConflict, result.Outcome);
    }

    [Fact]
    public async Task NewOrderOutsideTheTimestampWindowIsRefused()
    {
        var merchant = await TestMerchant.SeedAsync(database);

        var result = await merchant.InitiateAsync("order-1", 60m, DateTimeOffset.UtcNow.AddMinutes(-6));

        Assert.Equal(InitiateTransactionOutcome.TimestampOutOfWindow, result.Outcome);
        Assert.Equal(0, await CountAsync(merchant));
    }

    [Fact]
    public async Task RepeatAfterTheWindowStillFindsTheTransaction()
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var createdAt = DateTimeOffset.UtcNow.AddMinutes(-20);
        var existing = Transaction.Initiate(
            Guid.NewGuid(), merchant.MerchantId, "order-1", createdAt, Money.Create(60m, "RSD"), createdAt);
        await using (var db = database.CreateContext())
        {
            db.Add(existing);
            await db.SaveChangesAsync(CancellationToken);
        }

        var result = await merchant.InitiateAsync("order-1", 60m, createdAt);

        Assert.Equal(InitiateTransactionOutcome.AlreadyExists, result.Outcome);
        Assert.Equal(existing.Id, result.TransactionId);
    }

    [Fact]
    public async Task SameOrderIdForAnotherMerchantIsANewTransaction()
    {
        var first = await TestMerchant.SeedAsync(database);
        var second = await TestMerchant.SeedAsync(database);
        await first.InitiateAsync("order-1", 60m);

        var result = await second.InitiateAsync("order-1", 60m);

        Assert.Equal(InitiateTransactionOutcome.Created, result.Outcome);
    }

    private async Task<int> CountAsync(TestMerchant merchant)
    {
        await using var db = database.CreateContext();
        return await db.Set<Transaction>().CountAsync(t => t.MerchantId == merchant.MerchantId, CancellationToken);
    }
}

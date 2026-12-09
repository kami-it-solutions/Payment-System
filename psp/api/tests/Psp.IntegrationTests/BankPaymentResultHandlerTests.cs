using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Psp.Application.Payments.CompletePayment;
using Psp.Application.Webhooks;
using Psp.Domain.Common;
using Psp.Domain.Payments;
using Psp.Domain.Transactions;
using Psp.Domain.Webhooks;
using Psp.PaymentMethods.Card;
using Psp.PaymentMethods.Card.Bank;

namespace Psp.IntegrationTests;

public sealed class BankPaymentResultHandlerTests(PostgresFixture database)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ApprovedResultCompletesTheTransactionAndTheAttempt()
    {
        var (transactionId, payment) = await StartAsync(60m);
        var result = ResultFor(payment, BankPaymentStatus.Approved);

        var outcome = await ApplyAsync(result);

        Assert.Equal(CompletePaymentOutcome.Applied, outcome);
        var (transaction, attempt) = await LoadAsync(transactionId);
        Assert.Equal(TransactionStatus.Succeeded, transaction.Status);
        Assert.NotNull(transaction.CompletedAt);
        Assert.Equal(PaymentAttemptStatus.Succeeded, attempt.Status);
        Assert.Equal(result.GlobalTransactionId.ToString(), attempt.ProviderTransactionId);
        Assert.Equal(result.AcquirerTimestamp, attempt.PaidAt);
        Assert.Null(attempt.ResultCode);
        Assert.NotNull(attempt.CompletedAt);
    }

    [Fact]
    public async Task ApprovedResultQueuesTheWebhookInTheSameTransaction()
    {
        var (transactionId, payment) = await StartAsync(60m);
        var result = ResultFor(payment, BankPaymentStatus.Approved);

        await ApplyAsync(result);

        var entry = Assert.Single(await LoadOutboxAsync(transactionId));
        Assert.Equal(TransactionStatus.Succeeded, entry.EventType);
        Assert.Equal(WebhookOutboxStatus.Pending, entry.Status);
        Assert.Equal(0, entry.AttemptCount);
        var body = JsonSerializer.Deserialize<PaymentResultWebhookBody>(entry.Payload, JsonSerializerOptions.Web)!;
        Assert.Equal(entry.Id, body.EventId);
        Assert.Equal(transactionId, body.TransactionId);
        Assert.Equal("Succeeded", body.Status);
        Assert.Equal("60.00", body.Amount);
        Assert.Equal("RSD", body.Currency);
        Assert.Equal(result.GlobalTransactionId.ToString(), body.GlobalTransactionId);
        Assert.Equal(result.AcquirerTimestamp, body.PaidAt);
    }

    [Fact]
    public async Task SameResultTwiceQueuesOneWebhook()
    {
        var (transactionId, payment) = await StartAsync(60m);
        var result = ResultFor(payment, BankPaymentStatus.Approved);

        await ApplyAsync(result);
        await ApplyAsync(result);

        Assert.Single(await LoadOutboxAsync(transactionId));
    }

    [Fact]
    public async Task DeclinedResultQueuesAWebhookWithoutPaidAt()
    {
        var (transactionId, payment) = await StartAsync(60m);

        await ApplyAsync(ResultFor(payment, BankPaymentStatus.Declined, "INSUFFICIENT_FUNDS"));

        var entry = Assert.Single(await LoadOutboxAsync(transactionId));
        var body = JsonSerializer.Deserialize<PaymentResultWebhookBody>(entry.Payload, JsonSerializerOptions.Web)!;
        Assert.Equal("Failed", body.Status);
        Assert.Equal("INSUFFICIENT_FUNDS", body.ResultCode);
        Assert.Null(body.PaidAt);
    }

    [Fact]
    public async Task MerchantWithoutAWebhookGetsNoOutboxRow()
    {
        var merchant = await TestMerchant.SeedAsync(database, withWebhook: false);
        var transactionId = (await merchant.InitiateAsync(Guid.NewGuid().ToString(), 60m)).TransactionId;
        var payment = await CardCheckout.StartAsync(database, transactionId);

        Assert.Equal(CompletePaymentOutcome.Applied, await ApplyAsync(ResultFor(payment, BankPaymentStatus.Approved)));
        Assert.Empty(await LoadOutboxAsync(transactionId));
    }

    [Theory]
    [InlineData(BankPaymentStatus.Declined, "INSUFFICIENT_FUNDS", TransactionStatus.Failed, PaymentAttemptStatus.Failed)]
    [InlineData(BankPaymentStatus.Error, "RATE_UNAVAILABLE", TransactionStatus.Error, PaymentAttemptStatus.Error)]
    public async Task UnsuccessfulResultKeepsTheBankResultCode(
        BankPaymentStatus status, string resultCode, TransactionStatus transactionStatus, PaymentAttemptStatus attemptStatus)
    {
        var (transactionId, payment) = await StartAsync(60m);

        var outcome = await ApplyAsync(ResultFor(payment, status, resultCode));

        Assert.Equal(CompletePaymentOutcome.Applied, outcome);
        var (transaction, attempt) = await LoadAsync(transactionId);
        Assert.Equal(transactionStatus, transaction.Status);
        Assert.Equal(attemptStatus, attempt.Status);
        Assert.Equal(resultCode, attempt.ResultCode);
    }

    [Fact]
    public async Task ApprovedResultWithAnotherAmountIsAnError()
    {
        var (transactionId, payment) = await StartAsync(60m);

        var outcome = await ApplyAsync(ResultFor(payment, BankPaymentStatus.Approved, amount: 6m));

        Assert.Equal(CompletePaymentOutcome.Applied, outcome);
        var (transaction, attempt) = await LoadAsync(transactionId);
        Assert.Equal(TransactionStatus.Error, transaction.Status);
        Assert.Equal(PaymentResultCodes.AmountMismatch, attempt.ResultCode);
    }

    [Fact]
    public async Task SameResultTwiceIsAcceptedOnce()
    {
        var (transactionId, payment) = await StartAsync(60m);
        var result = ResultFor(payment, BankPaymentStatus.Approved);
        await ApplyAsync(result);
        var completedAt = (await LoadAsync(transactionId)).Transaction.CompletedAt;

        var outcome = await ApplyAsync(result);

        Assert.Equal(CompletePaymentOutcome.AlreadyApplied, outcome);
        Assert.Equal(completedAt, (await LoadAsync(transactionId)).Transaction.CompletedAt);
    }

    [Fact]
    public async Task ConcurrentSameResultsApplyOnce()
    {
        var (_, payment) = await StartAsync(60m);
        var result = ResultFor(payment, BankPaymentStatus.Approved);

        var outcomes = await Task.WhenAll(ApplyAsync(result), ApplyAsync(result));

        Assert.Single(outcomes, o => o == CompletePaymentOutcome.Applied);
        Assert.Single(outcomes, o => o == CompletePaymentOutcome.AlreadyApplied);
    }

    [Fact]
    public async Task AnotherResultAfterAFinalOneIsAConflict()
    {
        var (transactionId, payment) = await StartAsync(60m);
        await ApplyAsync(ResultFor(payment, BankPaymentStatus.Approved));

        var outcome = await ApplyAsync(ResultFor(payment, BankPaymentStatus.Declined, "INSUFFICIENT_FUNDS"));

        Assert.Equal(CompletePaymentOutcome.Conflict, outcome);
        Assert.Equal(TransactionStatus.Succeeded, (await LoadAsync(transactionId)).Transaction.Status);
    }

    [Fact]
    public async Task ResultForAnUnknownPaymentIsNotFound()
    {
        var (_, payment) = await StartAsync(60m);

        Assert.Equal(
            CompletePaymentOutcome.NotFound,
            await ApplyAsync(ResultFor(payment, BankPaymentStatus.Approved) with { Stan = "999999" }));
        Assert.Equal(
            CompletePaymentOutcome.NotFound,
            await ApplyAsync(ResultFor(payment, BankPaymentStatus.Approved) with { PaymentId = Guid.NewGuid() }));
    }

    private async Task<(Guid TransactionId, CardPayment Payment)> StartAsync(decimal amount)
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var transactionId = (await merchant.InitiateAsync(Guid.NewGuid().ToString(), amount)).TransactionId;
        return (transactionId, await CardCheckout.StartAsync(database, transactionId));
    }

    private static BankPaymentResult ResultFor(
        CardPayment payment, BankPaymentStatus status, string? resultCode = null, decimal amount = 60m) =>
        new(
            payment.BankMerchantId,
            payment.Stan,
            payment.PspTimestamp,
            payment.PaymentId!.Value,
            status,
            resultCode,
            Money.Create(amount, "RSD"),
            Guid.CreateVersion7(),
            new DateTimeOffset(2026, 12, 8, 10, 17, 2, TimeSpan.Zero).AddTicks(6543210));

    private async Task<CompletePaymentOutcome> ApplyAsync(BankPaymentResult result)
    {
        await using var db = database.CreateContext();
        var handler = new BankPaymentResultHandler(db, new CompletePaymentHandler(db, TimeProvider.System));
        return await handler.HandleAsync(result, CancellationToken);
    }

    private async Task<List<WebhookOutboxEntry>> LoadOutboxAsync(Guid transactionId)
    {
        await using var db = database.CreateContext();
        return await db.Set<WebhookOutboxEntry>().AsNoTracking()
            .Where(e => e.TransactionId == transactionId)
            .ToListAsync(CancellationToken);
    }

    private async Task<(Transaction Transaction, PaymentAttempt Attempt)> LoadAsync(Guid transactionId)
    {
        await using var db = database.CreateContext();
        var transaction = await db.Set<Transaction>().AsNoTracking().SingleAsync(t => t.Id == transactionId, CancellationToken);
        var attempt = await db.Set<PaymentAttempt>().AsNoTracking().SingleAsync(a => a.TransactionId == transactionId, CancellationToken);
        return (transaction, attempt);
    }
}

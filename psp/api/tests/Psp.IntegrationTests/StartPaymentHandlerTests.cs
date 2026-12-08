using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Psp.Application.Payments;
using Psp.Application.Payments.StartPayment;
using Psp.Domain.PaymentMethods;
using Psp.Domain.Payments;
using Psp.Domain.Transactions;
using Psp.PaymentMethods.Card;
using Psp.PaymentMethods.Card.Bank;

namespace Psp.IntegrationTests;

public sealed class StartPaymentHandlerTests(PostgresFixture database) : IDisposable
{
    private readonly StubBank _bank = new();

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CardChoiceRedirectsToTheBankAndMovesTheTransactionToProcessing()
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var transactionId = (await merchant.InitiateAsync("order-1", 60m)).TransactionId;

        var result = await StartAsync(transactionId);

        Assert.Equal(StartPaymentOutcome.Redirect, result.Outcome);
        var request = Assert.Single(_bank.Requests);
        Assert.Equal(TestMerchant.BankMerchantId, request.GetProperty("merchantId").GetString());
        Assert.Equal("60.00", request.GetProperty("amount").GetString());
        Assert.Equal("RSD", request.GetProperty("currency").GetString());
        Assert.Matches("^[0-9]{6}$", request.GetProperty("stan").GetString());
        Assert.Equal(TestMerchant.DisplayName, request.GetProperty("merchantDisplayName").GetString());

        await using var db = database.CreateContext();
        var attempt = await db.Set<PaymentAttempt>().SingleAsync(a => a.TransactionId == transactionId, CancellationToken);
        var payment = await db.Set<CardPayment>().SingleAsync(p => p.PaymentAttemptId == attempt.Id, CancellationToken);
        Assert.Equal(PaymentAttemptStatus.Redirected, attempt.Status);
        Assert.Equal(result.RedirectUrl!.ToString(), attempt.RedirectUrl);
        Assert.Equal(StubBank.PaymentUrl(payment.PaymentId!.Value), result.RedirectUrl);
        Assert.Equal(TransactionStatus.Processing, await StatusAsync(transactionId));
    }

    [Fact]
    public async Task RepeatedChoiceReturnsTheSameUrlWithoutCallingTheBank()
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var transactionId = (await merchant.InitiateAsync("order-1", 60m)).TransactionId;
        var first = await StartAsync(transactionId);

        var second = await StartAsync(transactionId);

        Assert.Equal(first, second);
        Assert.Single(_bank.Requests);
    }

    [Fact]
    public async Task RetryAfterBankFailureSendsTheSameStanAndTimestamp()
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var transactionId = (await merchant.InitiateAsync("order-1", 60m)).TransactionId;
        _bank.FailNext(1);

        var failed = await StartAsync(transactionId);

        Assert.Equal(StartPaymentOutcome.ProviderUnavailable, failed.Outcome);
        Assert.Equal(TransactionStatus.Initiated, await StatusAsync(transactionId));

        var retried = await StartAsync(transactionId);

        Assert.Equal(StartPaymentOutcome.Redirect, retried.Outcome);
        var requests = _bank.Requests.ToArray();
        Assert.Equal(2, requests.Length);
        Assert.Equal(requests[0].GetProperty("stan").GetString(), requests[1].GetProperty("stan").GetString());
        Assert.Equal(requests[0].GetProperty("pspTimestamp").GetString(), requests[1].GetProperty("pspTimestamp").GetString());
    }

    [Fact]
    public async Task ConcurrentChoicesShareOneAttempt()
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var transactionId = (await merchant.InitiateAsync("order-1", 60m)).TransactionId;

        var results = await Task.WhenAll(StartAsync(transactionId), StartAsync(transactionId));

        Assert.All(results, r => Assert.Equal(StartPaymentOutcome.Redirect, r.Outcome));
        Assert.Equal(results[0].RedirectUrl, results[1].RedirectUrl);
        await using var db = database.CreateContext();
        Assert.Equal(1, await db.Set<PaymentAttempt>().CountAsync(a => a.TransactionId == transactionId, CancellationToken));
    }

    [Fact]
    public async Task ExpiredTransactionIsRefused()
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var transactionId = (await merchant.InitiateAsync("order-1", 60m)).TransactionId;

        var result = await StartAsync(transactionId, now: DateTimeOffset.UtcNow + Transaction.Lifetime + TimeSpan.FromMinutes(1));

        Assert.Equal(StartPaymentOutcome.TransactionExpired, result.Outcome);
        Assert.Empty(_bank.Requests);
    }

    [Theory]
    [InlineData(PaymentMethodCodes.IpsQr)]
    [InlineData("paypal")]
    [InlineData("unknown")]
    public async Task MethodThatIsNotSubscribedAndEnabledIsNotAvailable(string code)
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var transactionId = (await merchant.InitiateAsync("order-1", 60m)).TransactionId;

        var result = await StartAsync(transactionId, code);

        Assert.Equal(StartPaymentOutcome.PaymentMethodNotAvailable, result.Outcome);
    }

    [Fact]
    public async Task MerchantWithoutCardConfigIsAProviderRejection()
    {
        var merchant = await TestMerchant.SeedAsync(database, withCardConfig: false);
        var transactionId = (await merchant.InitiateAsync("order-1", 60m)).TransactionId;

        var result = await StartAsync(transactionId);

        Assert.Equal(StartPaymentOutcome.ProviderRejected, result.Outcome);
        Assert.Empty(_bank.Requests);
        Assert.Equal(TransactionStatus.Initiated, await StatusAsync(transactionId));
    }

    [Fact]
    public async Task UnknownTransactionIsNotFound() =>
        Assert.Equal(StartPaymentOutcome.TransactionNotFound, (await StartAsync(Guid.NewGuid())).Outcome);

    private async Task<StartPaymentResult> StartAsync(
        Guid transactionId, string code = PaymentMethodCodes.Card, DateTimeOffset? now = null)
    {
        var timeProvider = now is null ? TimeProvider.System : new FixedTimeProvider(now.Value);
        await using var db = database.CreateContext();
        var bank = new BankClient(new HttpClient(_bank, disposeHandler: false) { BaseAddress = new Uri("https://bank.test") });
        await using var services = new ServiceCollection()
            .AddKeyedSingleton<IPaymentMethodPlugin>(
                PaymentMethodCodes.Card, new CardPaymentPlugin(db, bank, timeProvider, NullLogger<CardPaymentPlugin>.Instance))
            .BuildServiceProvider();

        return await new StartPaymentHandler(db, services, timeProvider)
            .HandleAsync(new StartPaymentCommand(transactionId, code), CancellationToken);
    }

    private async Task<TransactionStatus> StatusAsync(Guid transactionId)
    {
        await using var db = database.CreateContext();
        return await db.Set<Transaction>().Where(t => t.Id == transactionId).Select(t => t.Status).SingleAsync(CancellationToken);
    }

    public void Dispose() => _bank.Dispose();

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

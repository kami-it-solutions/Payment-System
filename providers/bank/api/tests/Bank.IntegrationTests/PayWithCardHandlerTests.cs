using Bank.Application.Acquiring.PayWithCard;
using Bank.Domain.Acquiring;
using Bank.Domain.Issuing;
using Microsoft.EntityFrameworkCore;

namespace Bank.IntegrationTests;

public sealed class PayWithCardHandlerTests(PostgresFixture database)
{
    [Fact]
    public async Task ApprovedPaymentReservesTheAmount()
    {
        var bank = await SeedAsync(1000m);
        var paymentId = await bank.OpenPaymentAsync(60m);

        var result = await bank.PayAsync(paymentId, bank.Card());

        Assert.Equal(PaymentRequestStatus.Approved, result.Status);
        await using var db = database.CreateContext();
        var account = await db.Set<Account>().SingleAsync(a => a.Id == bank.AccountId, TestContext.Current.CancellationToken);
        Assert.Equal(940m, account.AvailableBalance);
        Assert.Equal(1000m, account.Balance);
        var reservation = await db.Set<Reservation>().SingleAsync(r => r.PaymentRequestId == paymentId, TestContext.Current.CancellationToken);
        Assert.Equal(60m, reservation.Amount);
        var request = await db.Set<PaymentRequest>().SingleAsync(p => p.Id == paymentId, TestContext.Current.CancellationToken);
        Assert.Equal(bank.CardId, request.CardId);
        Assert.NotNull(request.GlobalTransactionId);
        Assert.NotNull(request.AcquirerTimestamp);
    }

    [Fact]
    public async Task WrongSecurityCodeIsDeclinedWithoutReservation()
    {
        var bank = await SeedAsync(1000m);
        var paymentId = await bank.OpenPaymentAsync(60m);
        var rightCode = TestBank.SecurityCodes.Calculate(bank.Pan, TestBank.ExpiryMonth, TestBank.ExpiryYear);

        var result = await bank.PayAsync(paymentId, bank.Card(rightCode == "000" ? "001" : "000"));

        Assert.Equal(PaymentRequestStatus.Declined, result.Status);
        Assert.Equal(PaymentResultCode.InvalidCardData, result.ResultCode);
        Assert.Equal([paymentId], bank.PspNotifier.Notified);
        await AssertNothingReservedAsync(bank, paymentId, 1000m);
    }

    [Fact]
    public async Task UnknownCardIsDeclined()
    {
        var bank = await SeedAsync(1000m);
        var paymentId = await bank.OpenPaymentAsync(60m);

        var result = await bank.PayAsync(paymentId, new("4000000000000002", 12, 2030, "123"));

        Assert.Equal(PaymentResultCode.InvalidCardData, result.ResultCode);
        Assert.Null(result.CardId);
    }

    [Fact]
    public async Task NotEnoughMoneyIsDeclined()
    {
        var bank = await SeedAsync(50m);
        var paymentId = await bank.OpenPaymentAsync(60m);

        var result = await bank.PayAsync(paymentId, bank.Card());

        Assert.Equal(PaymentResultCode.InsufficientFunds, result.ResultCode);
        await AssertNothingReservedAsync(bank, paymentId, 50m);
    }

    [Fact]
    public async Task OtherCurrencyEndsInError()
    {
        var bank = await SeedAsync(300m, "EUR");
        var paymentId = await bank.OpenPaymentAsync(60m);

        var result = await bank.PayAsync(paymentId, bank.Card());

        Assert.Equal(PaymentRequestStatus.Error, result.Status);
        Assert.Equal(PaymentResultCode.CurrencyNotSupported, result.ResultCode);
        await AssertNothingReservedAsync(bank, paymentId, 300m);
    }

    [Fact]
    public async Task LateSubmitMarksTheRequestExpired()
    {
        var bank = await SeedAsync(1000m);
        var openedAt = DateTimeOffset.UtcNow - PaymentRequest.Lifetime - TimeSpan.FromMinutes(1);
        var paymentId = await bank.OpenPaymentAsync(60m, openedAt);

        var result = await bank.PayAsync(paymentId, bank.Card());

        Assert.Equal(PayWithCardOutcome.Expired, result.Outcome);
        await using var db = database.CreateContext();
        var request = await db.Set<PaymentRequest>().SingleAsync(p => p.Id == paymentId, TestContext.Current.CancellationToken);
        Assert.Equal(PaymentRequestStatus.Expired, request.Status);
        Assert.Empty(bank.PspNotifier.Notified);
        await AssertNothingReservedAsync(bank, paymentId, 1000m);
    }

    [Fact]
    public async Task SecondSubmitGetsTheFirstResult()
    {
        var bank = await SeedAsync(1000m);
        var paymentId = await bank.OpenPaymentAsync(60m);

        var first = await bank.PayAsync(paymentId, bank.Card());
        var second = await bank.PayAsync(paymentId, bank.Card("999"));

        Assert.True(first.CompletedNow);
        Assert.Equal(first with { CompletedNow = false }, second);
        Assert.Equal([paymentId], bank.PspNotifier.Notified);
        await AssertReservedOnceAsync(bank, 940m);
    }

    [Fact]
    public async Task ParallelSubmitsOfOneFormReserveOnce()
    {
        var bank = await SeedAsync(1000m);
        var paymentId = await bank.OpenPaymentAsync(60m);

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => bank.PayAsync(paymentId, bank.Card())));

        Assert.All(results, r => Assert.Equal(PaymentRequestStatus.Approved, r.Status));
        Assert.Single(results, r => r.CompletedNow);
        Assert.Equal([paymentId], bank.PspNotifier.Notified);
        await AssertReservedOnceAsync(bank, 940m);
    }

    [Fact]
    public async Task ParallelPaymentsFromOneAccountKeepAnExactBalance()
    {
        var bank = await SeedAsync(1200m);
        var paymentIds = new List<Guid>();
        for (var i = 0; i < 50; i++)
        {
            paymentIds.Add(await bank.OpenPaymentAsync(60m));
        }

        var results = await Task.WhenAll(paymentIds.Select(id => bank.PayAsync(id, bank.Card())));

        Assert.Equal(20, results.Count(r => r.Status == PaymentRequestStatus.Approved));
        Assert.Equal(30, results.Count(r => r.ResultCode == PaymentResultCode.InsufficientFunds));
        await using var db = database.CreateContext();
        var account = await db.Set<Account>().SingleAsync(a => a.Id == bank.AccountId, TestContext.Current.CancellationToken);
        Assert.Equal(0m, account.AvailableBalance);
        Assert.Equal(20, await db.Set<Reservation>().CountAsync(r => r.AccountId == bank.AccountId, TestContext.Current.CancellationToken));
    }

    private async Task<TestBank> SeedAsync(decimal balance, string currency = "RSD")
    {
        var bank = new TestBank(database);
        await bank.SeedAsync(balance, currency);
        return bank;
    }

    private async Task AssertNothingReservedAsync(TestBank bank, Guid paymentId, decimal availableBalance)
    {
        await using var db = database.CreateContext();
        var account = await db.Set<Account>().SingleAsync(a => a.Id == bank.AccountId, TestContext.Current.CancellationToken);
        Assert.Equal(availableBalance, account.AvailableBalance);
        Assert.False(await db.Set<Reservation>().AnyAsync(r => r.PaymentRequestId == paymentId, TestContext.Current.CancellationToken));
    }

    private async Task AssertReservedOnceAsync(TestBank bank, decimal availableBalance)
    {
        await using var db = database.CreateContext();
        var account = await db.Set<Account>().SingleAsync(a => a.Id == bank.AccountId, TestContext.Current.CancellationToken);
        Assert.Equal(availableBalance, account.AvailableBalance);
        Assert.Equal(1, await db.Set<Reservation>().CountAsync(r => r.AccountId == bank.AccountId, TestContext.Current.CancellationToken));
    }
}

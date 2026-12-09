using Psp.Application.Payments.CompletePayment;
using Psp.Application.Payments.ReturnToMerchant;
using Psp.Domain.Common;
using Psp.PaymentMethods.Card;
using Psp.PaymentMethods.Card.Bank;

namespace Psp.IntegrationTests;

public sealed class BankReturnHandlerTests(PostgresFixture database)
{
    private static readonly MerchantReturnTiming _noWait = new(TimeSpan.Zero, TimeSpan.FromMilliseconds(50));

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(BankPaymentStatus.Approved, TestMerchant.SuccessUrl, MerchantReturnStatus.Succeeded)]
    [InlineData(BankPaymentStatus.Declined, TestMerchant.FailedUrl, MerchantReturnStatus.Failed)]
    [InlineData(BankPaymentStatus.Error, TestMerchant.ErrorUrl, MerchantReturnStatus.Error)]
    public async Task FinalResultLeadsToTheMatchingMerchantUrl(BankPaymentStatus status, string url, MerchantReturnStatus returnStatus)
    {
        var (orderId, payment) = await StartAsync();
        await ApplyAsync(payment, status);

        var merchantReturn = await ReturnAsync(payment.PaymentId!.Value, _noWait);

        Assert.Equal(new MerchantReturn(url, orderId, returnStatus), merchantReturn);
    }

    [Fact]
    public async Task MissingResultLeadsToTheErrorUrlAsPending()
    {
        var (orderId, payment) = await StartAsync();

        var merchantReturn = await ReturnAsync(payment.PaymentId!.Value, _noWait);

        Assert.Equal(new MerchantReturn(TestMerchant.ErrorUrl, orderId, MerchantReturnStatus.Pending), merchantReturn);
    }

    [Fact]
    public async Task ResultArrivingDuringTheWaitIsUsed()
    {
        var (_, payment) = await StartAsync();
        var timing = new MerchantReturnTiming(TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(50));

        var returning = ReturnAsync(payment.PaymentId!.Value, timing);
        await Task.Delay(TimeSpan.FromMilliseconds(200), CancellationToken);
        await ApplyAsync(payment, BankPaymentStatus.Approved);

        Assert.Equal(MerchantReturnStatus.Succeeded, (await returning)!.Status);
    }

    [Fact]
    public async Task UnknownPaymentHasNoReturn() =>
        Assert.Null(await ReturnAsync(Guid.NewGuid(), _noWait));

    private async Task<(string OrderId, CardPayment Payment)> StartAsync()
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var orderId = Guid.NewGuid().ToString();
        var transactionId = (await merchant.InitiateAsync(orderId, 60m)).TransactionId;
        return (orderId, await CardCheckout.StartAsync(database, transactionId));
    }

    private async Task ApplyAsync(CardPayment payment, BankPaymentStatus status)
    {
        await using var db = database.CreateContext();
        var handler = new BankPaymentResultHandler(db, new CompletePaymentHandler(db, TimeProvider.System));
        var result = new BankPaymentResult(
            payment.BankMerchantId,
            payment.Stan,
            payment.PspTimestamp,
            payment.PaymentId!.Value,
            status,
            null,
            Money.Create(60m, "RSD"),
            Guid.CreateVersion7(),
            DateTimeOffset.UtcNow);
        Assert.Equal(CompletePaymentOutcome.Applied, await handler.HandleAsync(result, CancellationToken));
    }

    private async Task<MerchantReturn?> ReturnAsync(Guid paymentId, MerchantReturnTiming timing)
    {
        await using var db = database.CreateContext();
        var handler = new BankReturnHandler(db, new ReturnToMerchantHandler(db, TimeProvider.System, timing));
        return await handler.HandleAsync(paymentId, CancellationToken);
    }
}

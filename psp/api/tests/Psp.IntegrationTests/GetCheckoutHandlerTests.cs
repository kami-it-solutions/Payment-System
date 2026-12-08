using Psp.Application.Checkout.GetCheckout;
using Psp.Domain.Common;
using Psp.Domain.PaymentMethods;

namespace Psp.IntegrationTests;

public sealed class GetCheckoutHandlerTests(PostgresFixture database)
{
    [Fact]
    public async Task CheckoutShowsTheMerchantAmountAndOnlyEnabledSubscribedMethods()
    {
        var merchant = await TestMerchant.SeedAsync(database);
        var initiated = await merchant.InitiateAsync("order-1", 60m);

        var details = await GetAsync(initiated.TransactionId);

        Assert.NotNull(details);
        Assert.Equal(TestMerchant.DisplayName, details.MerchantDisplayName);
        Assert.Equal(Money.Create(60m, "RSD"), details.Amount);
        Assert.Equal(CheckoutState.Open, details.State);
        Assert.Equal([PaymentMethodCodes.Card], details.PaymentMethods);
    }

    [Fact]
    public async Task UnknownTransactionIsNotFound() => Assert.Null(await GetAsync(Guid.NewGuid()));

    private async Task<CheckoutDetails?> GetAsync(Guid transactionId)
    {
        await using var db = database.CreateContext();
        return await new GetCheckoutHandler(db, TimeProvider.System).HandleAsync(transactionId, TestContext.Current.CancellationToken);
    }
}

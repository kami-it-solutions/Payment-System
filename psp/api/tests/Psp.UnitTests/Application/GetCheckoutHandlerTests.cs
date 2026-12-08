using Psp.Application.Checkout.GetCheckout;
using Psp.Domain.Common;
using Psp.Domain.Transactions;

namespace Psp.UnitTests.Application;

public sealed class GetCheckoutHandlerTests
{
    private static readonly DateTimeOffset _createdAt = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void InitiatedTransactionIsOpenUntilItExpires()
    {
        var transaction = Transaction.Initiate(
            Guid.NewGuid(), Guid.NewGuid(), "order-1", _createdAt, Money.Create(60m, "RSD"), _createdAt);

        Assert.Equal(CheckoutState.Open, GetCheckoutHandler.StateAt(transaction, _createdAt));
        Assert.Equal(CheckoutState.Expired, GetCheckoutHandler.StateAt(transaction, transaction.ExpiresAt));
    }
}

using Bank.Application.Acquiring.GetPaymentPage;
using Bank.Domain.Acquiring;
using Bank.Domain.Common;

namespace Bank.UnitTests.Application;

public sealed class GetPaymentPageHandlerTests
{
    private static readonly DateTimeOffset _openedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void OpenRequestShowsTheFormUntilItExpires()
    {
        var request = PaymentRequest.Open(
            Guid.NewGuid(), Guid.NewGuid(), "000001", _openedAt, Money.Create(60m, "RSD"), "NS Parking System", _openedAt);

        Assert.Equal(PaymentPageState.Open, GetPaymentPageHandler.StateAt(request, _openedAt));
        Assert.Equal(PaymentPageState.Expired, GetPaymentPageHandler.StateAt(request, request.ExpiresAt));
    }
}

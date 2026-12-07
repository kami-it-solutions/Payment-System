using Bank.Domain.Acquiring;
using Bank.Domain.Common;

namespace Bank.UnitTests.Domain;

public sealed class PaymentRequestTests
{
    private static readonly DateTimeOffset _openedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private static PaymentRequest OpenRequest() =>
        PaymentRequest.Open(Guid.NewGuid(), Guid.NewGuid(), "000001", _openedAt, Money.Create(60m, "RSD"), "NS Parking System", _openedAt);

    [Fact]
    public void OpenRequestExpiresAfterItsLifetime()
    {
        var request = OpenRequest();

        Assert.False(request.IsExpiredAt(_openedAt + PaymentRequest.Lifetime - TimeSpan.FromSeconds(1)));
        Assert.True(request.IsExpiredAt(_openedAt + PaymentRequest.Lifetime));
    }
}

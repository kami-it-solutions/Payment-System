using Parking.Domain.Common;
using Parking.Domain.Orders;
using Parking.Domain.Sessions;

namespace Parking.UnitTests.Domain;

public sealed class ParkingSessionTests
{
    private static readonly DateTimeOffset _activatedAt = new(2026, 12, 9, 9, 2, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _paidHoursEnd = new(2026, 12, 9, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void SessionStartsAtActivationForThePaidDuration()
    {
        var session = ParkingSession.StartNew(Guid.NewGuid(), Order(OrderPricing.Hourly, 120), _activatedAt, _paidHoursEnd);

        Assert.Equal(_activatedAt, session.StartsAt);
        Assert.Equal(_activatedAt.AddHours(2), session.EndsAt);
        Assert.Equal(SessionStatus.Active, session.Status);
    }

    [Fact]
    public void SessionEndsNoLaterThanThePaidHours()
    {
        var lateActivation = _paidHoursEnd.AddMinutes(-20);

        var session = ParkingSession.StartNew(Guid.NewGuid(), Order(OrderPricing.Hourly, 60), lateActivation, _paidHoursEnd);

        Assert.Equal(_paidHoursEnd, session.EndsAt);
    }

    [Fact]
    public void DayTicketEndsWithThePaidHours()
    {
        var session = ParkingSession.StartNew(Guid.NewGuid(), Order(OrderPricing.DayTicket, 600), _activatedAt, _paidHoursEnd);

        Assert.Equal(_paidHoursEnd, session.EndsAt);
    }

    private static ParkingOrder Order(OrderPricing pricing, short minutes) =>
        ParkingOrder.CreateNewSession(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "key-1",
            Guid.NewGuid(),
            "NS 123456",
            Guid.NewGuid(),
            pricing,
            minutes,
            Money.Create(100m, "RSD"),
            _activatedAt.AddMinutes(-2));
}

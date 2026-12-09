using Microsoft.EntityFrameworkCore;
using Parking.Application.Payments.ApplyPaymentResult;
using Parking.Domain.Common;
using Parking.Domain.Orders;
using Parking.Domain.Refunds;
using Parking.Domain.Sessions;

namespace Parking.IntegrationTests;

public sealed class ApplyPaymentResultHandlerTests(PostgresFixture database)
{
    private static readonly DateTimeOffset _activatedAt = TestParking.WednesdayMorning.AddMinutes(2);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SucceededResultActivatesTheSession()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync(minutes: 120);
        var command = TestParking.Succeeded(order);

        var outcome = await parking.ApplyAsync(command, _activatedAt);

        Assert.Equal(ApplyPaymentResultOutcome.Applied, outcome);
        var (paid, session) = await LoadAsync(order.Id);
        Assert.Equal(OrderStatus.Paid, paid.Status);
        Assert.Equal(command.GlobalTransactionId, paid.GlobalTransactionId);
        Assert.Equal(command.PaidAt, paid.PaidAt);
        Assert.Equal(_activatedAt, paid.CompletedAt);
        Assert.NotNull(session);
        Assert.Equal(paid.SessionId, session.Id);
        Assert.Equal(SessionStatus.Active, session.Status);
        Assert.Equal(parking.Plate, session.Plate);
        Assert.Equal(_activatedAt, session.StartsAt);
        Assert.Equal(_activatedAt.AddMinutes(120), session.EndsAt);
    }

    [Fact]
    public async Task SameWebhookTwiceStartsOneSession()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();
        var command = TestParking.Succeeded(order);
        await parking.ApplyAsync(command, _activatedAt);

        var outcome = await parking.ApplyAsync(command, _activatedAt.AddMinutes(1));

        Assert.Equal(ApplyPaymentResultOutcome.AlreadyApplied, outcome);
        Assert.Equal(1, await CountSessionsAsync(parking));
    }

    [Fact]
    public async Task ConcurrentSameWebhooksStartOneSession()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();
        var command = TestParking.Succeeded(order);

        var outcomes = await Task.WhenAll(parking.ApplyAsync(command, _activatedAt), parking.ApplyAsync(command, _activatedAt));

        Assert.Single(outcomes, o => o == ApplyPaymentResultOutcome.Applied);
        Assert.Single(outcomes, o => o == ApplyPaymentResultOutcome.AlreadyApplied);
        Assert.Equal(1, await CountSessionsAsync(parking));
    }

    [Theory]
    [InlineData(PspPaymentStatus.Failed, OrderStatus.Failed)]
    [InlineData(PspPaymentStatus.Error, OrderStatus.Error)]
    [InlineData(PspPaymentStatus.Expired, OrderStatus.Expired)]
    public async Task UnsuccessfulResultEndsTheOrderWithoutASession(PspPaymentStatus status, OrderStatus orderStatus)
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();

        var outcome = await parking.ApplyAsync(TestParking.Succeeded(order) with { Status = status }, _activatedAt);

        Assert.Equal(ApplyPaymentResultOutcome.Applied, outcome);
        var (ended, session) = await LoadAsync(order.Id);
        Assert.Equal(orderStatus, ended.Status);
        Assert.Null(ended.PaidAt);
        Assert.Null(session);
    }

    [Fact]
    public async Task AnotherAmountIsRefunded()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();

        await parking.ApplyAsync(TestParking.Succeeded(order, amount: 5m), _activatedAt);

        await AssertRefundPendingAsync(order.Id, RefundReasons.AmountMismatch);
    }

    [Fact]
    public async Task PspAmountMismatchErrorIsRefunded()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();
        var command = TestParking.Succeeded(order) with
        {
            Status = PspPaymentStatus.Error,
            ResultCode = RefundReasons.AmountMismatch,
        };

        await parking.ApplyAsync(command, _activatedAt);

        await AssertRefundPendingAsync(order.Id, RefundReasons.AmountMismatch);
    }

    [Fact]
    public async Task ResultAfterPaidHoursIsRefunded()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();
        var lateEvening = TestParking.WednesdayMorning.AddHours(11).AddMinutes(30);

        await parking.ApplyAsync(TestParking.Succeeded(order), lateEvening);

        await AssertRefundPendingAsync(order.Id, RefundReasons.PaidHoursEnded);
    }

    [Fact]
    public async Task SessionEndsAtTheEndOfPaidHours()
    {
        var parking = await TestParking.SeedAsync(database);
        var lastHour = TestParking.WednesdayMorning.AddHours(10).AddMinutes(30);
        var order = await parking.CreatePendingOrderAsync(now: lastHour);

        await parking.ApplyAsync(TestParking.Succeeded(order), lastHour.AddMinutes(5));

        var (_, session) = await LoadAsync(order.Id);
        Assert.Equal(TestParking.WednesdayMorning.AddHours(11), session!.EndsAt);
    }

    [Fact]
    public async Task ExpiredOrderPaidLateStillStartsTheSession()
    {
        var parking = await TestParking.SeedAsync(database);
        var first = await parking.CreatePendingOrderAsync();
        var later = TestParking.WednesdayMorning + ParkingOrder.Lifetime;
        await parking.CreatePendingOrderAsync("key-2", now: later);

        await parking.ApplyAsync(TestParking.Succeeded(first), later.AddMinutes(1));

        var (paid, session) = await LoadAsync(first.Id);
        Assert.Equal(OrderStatus.Paid, paid.Status);
        Assert.NotNull(session);
    }

    [Fact]
    public async Task SecondPaymentForAPlateWithAnActiveSessionIsRefunded()
    {
        var parking = await TestParking.SeedAsync(database);
        var first = await parking.CreatePendingOrderAsync();
        var later = TestParking.WednesdayMorning + ParkingOrder.Lifetime;
        var second = await parking.CreatePendingOrderAsync("key-2", now: later);
        await parking.ApplyAsync(TestParking.Succeeded(second), later.AddMinutes(1));

        await parking.ApplyAsync(TestParking.Succeeded(first), later.AddMinutes(5));

        await AssertRefundPendingAsync(first.Id, RefundReasons.ActiveSessionExists);
        Assert.Equal(1, await CountSessionsAsync(parking));
    }

    [Fact]
    public async Task AnotherResultAfterAFinalOneIsAConflict()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();
        await parking.ApplyAsync(TestParking.Succeeded(order), _activatedAt);

        var outcome = await parking.ApplyAsync(
            TestParking.Succeeded(order) with { Status = PspPaymentStatus.Failed }, _activatedAt.AddMinutes(1));

        Assert.Equal(ApplyPaymentResultOutcome.Conflict, outcome);
        Assert.Equal(OrderStatus.Paid, (await LoadAsync(order.Id)).Order.Status);
    }

    [Fact]
    public async Task ResultForAnUnknownOrderIsNotFound()
    {
        var parking = await TestParking.SeedAsync(database);
        var command = new ApplyPaymentResultCommand(
            Guid.NewGuid().ToString(), PspPaymentStatus.Succeeded, null, Money.Create(50m, "RSD"), "gtid", _activatedAt);

        Assert.Equal(ApplyPaymentResultOutcome.OrderNotFound, await parking.ApplyAsync(command, _activatedAt));
    }

    private async Task AssertRefundPendingAsync(Guid orderId, string reason)
    {
        var (order, session) = await LoadAsync(orderId);
        Assert.Equal(OrderStatus.RefundPending, order.Status);
        Assert.Null(session);

        await using var db = database.CreateContext();
        var refund = await db.Set<Refund>().AsNoTracking().SingleAsync(r => r.OrderId == orderId, CancellationToken);
        Assert.Equal(reason, refund.Reason);
        Assert.Equal(RefundStatus.Pending, refund.Status);
    }

    private async Task<(ParkingOrder Order, ParkingSession? Session)> LoadAsync(Guid orderId)
    {
        await using var db = database.CreateContext();
        var order = await db.Set<ParkingOrder>().AsNoTracking().SingleAsync(o => o.Id == orderId, CancellationToken);
        var session = order.SessionId is { } sessionId
            ? await db.Set<ParkingSession>().AsNoTracking().SingleAsync(s => s.Id == sessionId, CancellationToken)
            : null;
        return (order, session);
    }

    private async Task<int> CountSessionsAsync(TestParking parking)
    {
        await using var db = database.CreateContext();
        return await db.Set<ParkingSession>().CountAsync(s => s.Plate == parking.Plate, CancellationToken);
    }
}

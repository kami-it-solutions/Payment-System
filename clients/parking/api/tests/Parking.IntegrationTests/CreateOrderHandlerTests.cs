using Microsoft.EntityFrameworkCore;
using Parking.Application.Orders.CreateOrder;
using Parking.Application.Payments;
using Parking.Domain.Common;
using Parking.Domain.Orders;
using Parking.Domain.Sessions;

namespace Parking.IntegrationTests;

public sealed class CreateOrderHandlerTests(PostgresFixture database)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NewOrderIsPendingWithTheCheckoutUrl()
    {
        var parking = await TestParking.SeedAsync(database);

        var result = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1", minutes: 120));

        Assert.Equal(CreateOrderOutcome.Created, result.Outcome);
        var order = await FindOrderAsync(result.OrderId);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(Money.Create(100m, "RSD"), order.Amount);
        Assert.Equal(120, order.DurationMinutes);
        Assert.Equal(parking.Plate, order.Plate);
        Assert.Equal(result.CheckoutUrl!.ToString(), order.CheckoutUrl);
        Assert.Equal(TestParking.WednesdayMorning + ParkingOrder.Lifetime, order.ExpiresAt);
        var sent = Assert.Single(parking.Psp.Requests);
        Assert.Equal(order.MerchantOrderId, sent.MerchantOrderId);
        Assert.True(Guid.TryParse(order.MerchantOrderId, out _));
        Assert.NotEqual(order.Id.ToString(), order.MerchantOrderId);
    }

    [Fact]
    public async Task SameIdempotencyKeyReturnsTheSameOrderWithoutAnotherInit()
    {
        var parking = await TestParking.SeedAsync(database);
        var first = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1"));

        var second = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1"));

        Assert.Equal(CreateOrderOutcome.AlreadyExists, second.Outcome);
        Assert.Equal(first.OrderId, second.OrderId);
        Assert.Equal(first.CheckoutUrl, second.CheckoutUrl);
        Assert.Single(parking.Psp.Requests);
    }

    [Fact]
    public async Task SameIdempotencyKeyWithAnotherDurationIsAConflict()
    {
        var parking = await TestParking.SeedAsync(database);
        await parking.CreateOrderAsync(TestParking.Command(parking, "key-1"));

        var result = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1", minutes: 120));

        Assert.Equal(CreateOrderOutcome.IdempotencyConflict, result.Outcome);
    }

    [Fact]
    public async Task PendingOrderForThePlateAndZoneIsContinued()
    {
        var parking = await TestParking.SeedAsync(database);
        var first = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1"));

        var second = await parking.CreateOrderAsync(TestParking.Command(parking, "key-2", minutes: 120));

        Assert.Equal(CreateOrderOutcome.AlreadyExists, second.Outcome);
        Assert.Equal(first.OrderId, second.OrderId);
        Assert.Equal(1, await CountOrdersAsync(parking));
    }

    [Fact]
    public async Task ExpiredPendingOrderMakesRoomForANewOne()
    {
        var parking = await TestParking.SeedAsync(database);
        var first = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1"));
        var later = TestParking.WednesdayMorning + ParkingOrder.Lifetime;

        var second = await parking.CreateOrderAsync(TestParking.Command(parking, "key-2"), later);

        Assert.Equal(CreateOrderOutcome.Created, second.Outcome);
        Assert.NotEqual(first.OrderId, second.OrderId);
        Assert.Equal(OrderStatus.Expired, (await FindOrderAsync(first.OrderId)).Status);
    }

    [Fact]
    public async Task PlateWithAnActiveSessionCannotOrderAgain()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();
        await parking.ApplyAsync(TestParking.Succeeded(order), TestParking.WednesdayMorning.AddMinutes(2));

        var result = await parking.CreateOrderAsync(
            TestParking.Command(parking, "key-2"), TestParking.WednesdayMorning.AddMinutes(30));

        Assert.Equal(CreateOrderOutcome.ActiveSessionExists, result.Outcome);
        Assert.Single(parking.Psp.Requests);
    }

    [Fact]
    public async Task EndedSessionNoLongerBlocksThePlate()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();
        await parking.ApplyAsync(TestParking.Succeeded(order), TestParking.WednesdayMorning.AddMinutes(2));

        var result = await parking.CreateOrderAsync(
            TestParking.Command(parking, "key-2"), TestParking.WednesdayMorning.AddMinutes(62));

        Assert.Equal(CreateOrderOutcome.Created, result.Outcome);
        await using var db = database.CreateContext();
        var session = await db.Set<ParkingSession>().AsNoTracking().SingleAsync(s => s.Plate == parking.Plate, CancellationToken);
        Assert.Equal(SessionStatus.Expired, session.Status);
    }

    [Fact]
    public async Task ShownPriceThatDiffersIsRefusedWithTheCurrentPrice()
    {
        var parking = await TestParking.SeedAsync(database);

        var result = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1", shownAmount: 40m));

        Assert.Equal(CreateOrderOutcome.PriceChanged, result.Outcome);
        Assert.Equal(Money.Create(50m, "RSD"), result.CurrentPrice);
        Assert.Equal(0, await CountOrdersAsync(parking));
        Assert.Empty(parking.Psp.Requests);
    }

    [Fact]
    public async Task DurationOutsideTheZoneStepsIsRefused()
    {
        var parking = await TestParking.SeedAsync(database);

        var result = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1", minutes: 90));

        Assert.Equal(CreateOrderOutcome.DurationNotAllowed, result.Outcome);
    }

    [Fact]
    public async Task OrderOutsidePaidHoursIsRefused()
    {
        var parking = await TestParking.SeedAsync(database);
        var night = TestParking.WednesdayMorning.AddHours(12);

        var result = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1"), night);

        Assert.Equal(CreateOrderOutcome.OutsidePaidHours, result.Outcome);
    }

    [Fact]
    public async Task UnavailablePspLeavesThePendingOrderToRetry()
    {
        var parking = await TestParking.SeedAsync(database);
        parking.Psp.NextOutcome = PspTransactionOutcome.Unavailable;

        var failed = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1"));
        parking.Psp.NextOutcome = PspTransactionOutcome.Initiated;
        var retried = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1"));

        Assert.Equal(CreateOrderOutcome.ProviderUnavailable, failed.Outcome);
        Assert.Equal(CreateOrderOutcome.AlreadyExists, retried.Outcome);
        Assert.NotNull(retried.CheckoutUrl);
        Assert.Equal(2, parking.Psp.Requests.Count);
        Assert.Equal(parking.Psp.Requests[0].MerchantOrderId, parking.Psp.Requests[1].MerchantOrderId);
        Assert.Equal(OrderStatus.Pending, (await FindOrderAsync(retried.OrderId)).Status);
    }

    [Fact]
    public async Task RejectedInitEndsTheOrderInError()
    {
        var parking = await TestParking.SeedAsync(database);
        parking.Psp.NextOutcome = PspTransactionOutcome.Rejected;

        var result = await parking.CreateOrderAsync(TestParking.Command(parking, "key-1"));

        Assert.Equal(CreateOrderOutcome.ProviderError, result.Outcome);
        await using var db = database.CreateContext();
        var order = await db.Set<ParkingOrder>().SingleAsync(o => o.UserId == parking.UserId, CancellationToken);
        Assert.Equal(OrderStatus.Error, order.Status);
    }

    [Fact]
    public async Task DayTicketLastsUntilTheEndOfPaidHours()
    {
        var parking = await TestParking.SeedAsync(database);
        var command = TestParking.Command(parking, "key-1", shownAmount: 300m) with
        {
            Pricing = OrderPricing.DayTicket,
            DurationMinutes = null,
        };

        var result = await parking.CreateOrderAsync(command);

        Assert.Equal(CreateOrderOutcome.Created, result.Outcome);
        var order = await FindOrderAsync(result.OrderId);
        Assert.Equal(OrderPricing.DayTicket, order.Pricing);
        Assert.Equal(11 * 60, order.DurationMinutes);
    }

    private async Task<ParkingOrder> FindOrderAsync(Guid orderId)
    {
        await using var db = database.CreateContext();
        return await db.Set<ParkingOrder>().AsNoTracking().SingleAsync(o => o.Id == orderId, CancellationToken);
    }

    private async Task<int> CountOrdersAsync(TestParking parking)
    {
        await using var db = database.CreateContext();
        return await db.Set<ParkingOrder>().CountAsync(o => o.UserId == parking.UserId, CancellationToken);
    }
}

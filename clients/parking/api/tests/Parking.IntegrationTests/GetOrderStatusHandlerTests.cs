using Parking.Application.Orders.GetOrderStatus;
using Parking.Domain.Orders;

namespace Parking.IntegrationTests;

public sealed class GetOrderStatusHandlerTests(PostgresFixture database)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PendingOrderHasNoSession()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();

        var details = await GetAsync(parking.UserId, order.MerchantOrderId);

        Assert.NotNull(details);
        Assert.Equal(OrderStatus.Pending, details.Status);
        Assert.Equal("Test zona", details.ZoneName);
        Assert.Equal(parking.Plate, details.Plate);
        Assert.Null(details.Session);
    }

    [Fact]
    public async Task PaidOrderShowsItsSession()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();
        var activatedAt = TestParking.WednesdayMorning.AddMinutes(2);
        await parking.ApplyAsync(TestParking.Succeeded(order), activatedAt);

        var details = await GetAsync(parking.UserId, order.MerchantOrderId);

        Assert.Equal(OrderStatus.Paid, details!.Status);
        Assert.Equal(new SessionPeriod(activatedAt, activatedAt.AddHours(1)), details.Session);
    }

    [Fact]
    public async Task OrderOfAnotherVisitorIsNotFound()
    {
        var parking = await TestParking.SeedAsync(database);
        var order = await parking.CreatePendingOrderAsync();

        Assert.Null(await GetAsync(Guid.NewGuid(), order.MerchantOrderId));
    }

    private async Task<OrderStatusDetails?> GetAsync(Guid userId, string merchantOrderId)
    {
        await using var db = database.CreateContext();
        return await new GetOrderStatusHandler(db).HandleAsync(userId, merchantOrderId, CancellationToken);
    }
}

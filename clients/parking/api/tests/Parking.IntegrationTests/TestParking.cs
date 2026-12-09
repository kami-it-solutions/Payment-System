using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Parking.Application.Orders.CreateOrder;
using Parking.Application.Payments.ApplyPaymentResult;
using Parking.Domain.Common;
using Parking.Domain.Orders;
using Parking.Domain.Vehicles;
using Parking.Domain.Zones;

namespace Parking.IntegrationTests;

// One zone and one vehicle per test, so tests never meet on the plate and zone index.
internal sealed class TestParking(PostgresFixture database)
{
    public const decimal PricePerHour = 50m;

    // 10:00 in Belgrade. Npgsql writes only UTC offsets to timestamptz.
    public static readonly DateTimeOffset WednesdayMorning = new(2026, 12, 9, 9, 0, 0, TimeSpan.Zero);

    public Guid UserId { get; } = Guid.NewGuid();
    public Guid ZoneId { get; } = Guid.NewGuid();
    public Guid VehicleId { get; } = Guid.NewGuid();
    public string Plate { get; } = "NS " + Random.Shared.Next(100_000, 999_999);
    public StubPspClient Psp { get; } = new();

    public static async Task<TestParking> SeedAsync(PostgresFixture database)
    {
        var parking = new TestParking(database);

        await using var db = database.CreateContext();
        db.Add(new Zone
        {
            Id = parking.ZoneId,
            Code = "test-" + parking.ZoneId.ToString("N")[..12],
            Name = "Test zona",
            Currency = "RSD",
            MinDurationMinutes = 60,
            DurationStepMinutes = 60,
            DayTicketPrice = 300m,
            CreatedAt = WednesdayMorning,
            Tariffs =
            {
                new ZoneTariff
                {
                    DaysOfWeek = (TariffDays)127,
                    StartTime = new(7, 0),
                    EndTime = new(21, 0),
                    PricePerHour = PricePerHour,
                },
            },
        });
        db.Add(new Vehicle { Id = parking.VehicleId, UserId = parking.UserId, Plate = parking.Plate, CreatedAt = WednesdayMorning });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return parking;
    }

    public static CreateOrderCommand Command(
        TestParking parking, string idempotencyKey, short minutes = 60, decimal? shownAmount = null) =>
        new(
            parking.UserId,
            idempotencyKey,
            parking.ZoneId,
            parking.VehicleId,
            OrderPricing.Hourly,
            minutes,
            Money.Create(shownAmount ?? PricePerHour * minutes / 60, "RSD"));

    public async Task<CreateOrderResult> CreateOrderAsync(CreateOrderCommand command, DateTimeOffset? now = null)
    {
        await using var db = database.CreateContext();
        var handler = new CreateOrderHandler(db, Psp, new FixedTimeProvider(now ?? WednesdayMorning));

        return await handler.HandleAsync(command, TestContext.Current.CancellationToken);
    }

    public async Task<ParkingOrder> CreatePendingOrderAsync(
        string idempotencyKey = "key-1", short minutes = 60, DateTimeOffset? now = null)
    {
        var result = await CreateOrderAsync(Command(this, idempotencyKey, minutes), now);

        await using var db = database.CreateContext();
        return await db.Set<ParkingOrder>().AsNoTracking()
            .SingleAsync(o => o.Id == result.OrderId, TestContext.Current.CancellationToken);
    }

    public static ApplyPaymentResultCommand Succeeded(ParkingOrder order, decimal? amount = null) =>
        new(
            order.MerchantOrderId,
            PspPaymentStatus.Succeeded,
            null,
            amount is { } paid ? Money.Create(paid, order.Amount.Currency) : order.Amount,
            "gtid-" + order.Id,
            order.CreatedAt.AddMinutes(1));

    public async Task<ApplyPaymentResultOutcome> ApplyAsync(ApplyPaymentResultCommand command, DateTimeOffset now)
    {
        await using var db = database.CreateContext();
        var handler = new ApplyPaymentResultHandler(
            db, new FixedTimeProvider(now), NullLogger<ApplyPaymentResultHandler>.Instance);

        return await handler.HandleAsync(command, TestContext.Current.CancellationToken);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

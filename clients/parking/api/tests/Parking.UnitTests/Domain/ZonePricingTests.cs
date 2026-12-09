using Parking.Domain.Common;
using Parking.Domain.Zones;

namespace Parking.UnitTests.Domain;

public sealed class ZonePricingTests
{
    private const TariffDays MondayToFriday =
        TariffDays.Monday | TariffDays.Tuesday | TariffDays.Wednesday | TariffDays.Thursday | TariffDays.Friday;

    private static readonly TimeSpan _winter = TimeSpan.FromHours(1);
    private static readonly TimeSpan _summer = TimeSpan.FromHours(2);

    [Fact]
    public void DurationsRunInStepsUntilTheEndOfPaidHours()
    {
        var quote = ZonePricing.Quote(Zone(pricePerHour: 50m), Wednesday(10, 0));

        Assert.True(quote.IsPaidNow);
        Assert.Equal(Enumerable.Range(1, 11).Select(h => (short)(h * 60)), quote.Durations.Select(d => d.Minutes));
        Assert.Equal(Rsd(50m), quote.Durations[0].Price);
        Assert.Equal(Rsd(550m), quote.Durations[^1].Price);
        Assert.Equal(Wednesday(21, 0), quote.Durations[^1].EndsAt);
        Assert.DoesNotContain(quote.Durations, d => d.EndsAtPaidHoursEnd);
    }

    [Fact]
    public void LastStepEndsEarlyAtTheEndOfPaidHoursAndIsPaidInFull()
    {
        var quote = ZonePricing.Quote(Zone(pricePerHour: 60m, maxMinutes: 120), Wednesday(19, 30));

        Assert.Equal(2, quote.Durations.Count);
        Assert.Equal(Wednesday(20, 30), quote.Durations[0].EndsAt);
        Assert.False(quote.Durations[0].EndsAtPaidHoursEnd);
        Assert.Equal(Wednesday(21, 0), quote.Durations[1].EndsAt);
        Assert.True(quote.Durations[1].EndsAtPaidHoursEnd);
        Assert.Equal(Rsd(120m), quote.Durations[1].Price);
    }

    [Fact]
    public void OnlyOneShortenedStepIsOffered()
    {
        var quote = ZonePricing.Quote(Zone(pricePerHour: 50m), Wednesday(20, 30));

        var duration = Assert.Single(quote.Durations);
        Assert.Equal(60, duration.Minutes);
        Assert.Equal(Wednesday(21, 0), duration.EndsAt);
        Assert.True(duration.EndsAtPaidHoursEnd);
        Assert.Equal(Rsd(50m), duration.Price);
    }

    [Fact]
    public void MaximumDurationLimitsTheSteps()
    {
        var quote = ZonePricing.Quote(Zone(pricePerHour: 100m, maxMinutes: 60), Wednesday(10, 0));

        var duration = Assert.Single(quote.Durations);
        Assert.Equal(Rsd(100m), duration.Price);
    }

    [Fact]
    public void SaturdayUsesItsOwnPaidHours()
    {
        var quote = ZonePricing.Quote(Zone(pricePerHour: 50m), Saturday(13, 30));

        var duration = Assert.Single(quote.Durations);
        Assert.Equal(Saturday(14, 0), duration.EndsAt);
    }

    [Fact]
    public void SundayIsFreeUntilMondayMorning()
    {
        var quote = ZonePricing.Quote(Zone(pricePerHour: 50m), Wednesday(12, 0).AddDays(4));

        Assert.False(quote.IsPaidNow);
        Assert.Empty(quote.Durations);
        Assert.Null(quote.DayTicket);
        Assert.Equal(Wednesday(7, 0).AddDays(5), quote.FreeUntil);
    }

    [Fact]
    public void EndOfPaidHoursIsFreeUntilTheNextMorning()
    {
        var quote = ZonePricing.Quote(Zone(pricePerHour: 50m), Wednesday(21, 0));

        Assert.False(quote.IsPaidNow);
        Assert.Equal(Wednesday(7, 0).AddDays(1), quote.FreeUntil);
    }

    [Fact]
    public void FridayEveningIsFreeUntilSaturdayMorning()
    {
        var quote = ZonePricing.Quote(Zone(pricePerHour: 50m), Wednesday(22, 0).AddDays(2));

        Assert.Equal(Saturday(7, 0), quote.FreeUntil);
    }

    [Fact]
    public void EarlyMorningIsFreeUntilPaidHoursStart()
    {
        var quote = ZonePricing.Quote(Zone(pricePerHour: 50m), Wednesday(6, 0));

        Assert.Equal(Wednesday(7, 0), quote.FreeUntil);
    }

    [Fact]
    public void ZoneWithoutTariffsIsAlwaysFree()
    {
        var zone = new Zone
        {
            Code = "free",
            Name = "Free",
            Currency = "RSD",
            MinDurationMinutes = 60,
            DurationStepMinutes = 60,
        };

        var quote = ZonePricing.Quote(zone, Wednesday(10, 0));

        Assert.False(quote.IsPaidNow);
        Assert.Null(quote.FreeUntil);
    }

    [Fact]
    public void DayTicketIsOfferedWhenHoursCostMore()
    {
        var quote = ZonePricing.Quote(Zone(pricePerHour: 30m, dayTicketPrice: 95m), Wednesday(10, 0));

        Assert.Equal(new DayTicketOption(Rsd(95m), Wednesday(21, 0)), quote.DayTicket);
        Assert.False(quote.FindDuration(180)!.OfferDayTicket);
        Assert.True(quote.FindDuration(240)!.OfferDayTicket);
    }

    [Fact]
    public void PaidHoursFollowSummerTime()
    {
        var july = new DateTimeOffset(2026, 7, 15, 10, 0, 0, _summer);

        var quote = ZonePricing.Quote(Zone(pricePerHour: 50m), july);

        Assert.Equal(new DateTimeOffset(2026, 7, 15, 19, 0, 0, TimeSpan.Zero), quote.Durations[^1].EndsAt);
    }

    [Fact]
    public void PriceIsRoundedToTheCurrencyDecimals()
    {
        var zone = Zone(pricePerHour: 50m, stepMinutes: 20, minMinutes: 20);

        var quote = ZonePricing.Quote(zone, Wednesday(10, 0));

        Assert.Equal(Rsd(16.67m), quote.Durations[0].Price);
    }

    private static Zone Zone(
        decimal pricePerHour,
        short? maxMinutes = null,
        decimal? dayTicketPrice = null,
        short stepMinutes = 60,
        short minMinutes = 60) =>
        new()
        {
            Code = "test",
            Name = "Test",
            Currency = "RSD",
            MinDurationMinutes = minMinutes,
            MaxDurationMinutes = maxMinutes,
            DurationStepMinutes = stepMinutes,
            DayTicketPrice = dayTicketPrice,
            Tariffs =
            {
                new ZoneTariff { DaysOfWeek = MondayToFriday, StartTime = new(7, 0), EndTime = new(21, 0), PricePerHour = pricePerHour },
                new ZoneTariff { DaysOfWeek = TariffDays.Saturday, StartTime = new(7, 0), EndTime = new(14, 0), PricePerHour = pricePerHour },
            },
        };

    private static DateTimeOffset Wednesday(int hour, int minute) => new(2026, 12, 9, hour, minute, 0, _winter);

    private static DateTimeOffset Saturday(int hour, int minute) => new(2026, 12, 12, hour, minute, 0, _winter);

    private static Money Rsd(decimal amount) => Money.Create(amount, "RSD");
}

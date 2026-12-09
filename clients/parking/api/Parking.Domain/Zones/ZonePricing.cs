using Parking.Domain.Common;

namespace Parking.Domain.Zones;

public static class ZonePricing
{
    public static readonly TimeZoneInfo LocalTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    private const int DaysToSearchForPaidHours = 8;

    public static ZoneQuote Quote(Zone zone, DateTimeOffset now)
    {
        var local = TimeZoneInfo.ConvertTime(now, LocalTimeZone).DateTime;
        var timeOfDay = TimeOnly.FromDateTime(local);
        var tariff = zone.Tariffs.FirstOrDefault(t =>
            t.DaysOfWeek.HasFlag(ToTariffDay(local.DayOfWeek)) && t.StartTime <= timeOfDay && timeOfDay < t.EndTime);

        if (tariff is null)
        {
            return new ZoneQuote(zone.Currency, zone.DurationStepMinutes, [], null, FindNextPaidStart(zone, local), null);
        }

        var paidHoursEnd = ToOffset(local.Date + tariff.EndTime.ToTimeSpan());
        var dayTicket = zone.DayTicketPrice is { } dayTicketPrice
            ? new DayTicketOption(Money.Create(dayTicketPrice, zone.Currency), paidHoursEnd)
            : null;

        return new ZoneQuote(
            zone.Currency,
            zone.DurationStepMinutes,
            ListDurations(zone, tariff, now, paidHoursEnd, dayTicket),
            dayTicket,
            null,
            paidHoursEnd);
    }

    // Only the last step may end early at the end of the paid hours, and it is paid in full.
    private static List<DurationOption> ListDurations(
        Zone zone, ZoneTariff tariff, DateTimeOffset now, DateTimeOffset paidHoursEnd, DayTicketOption? dayTicket)
    {
        var durations = new List<DurationOption>();
        var step = zone.DurationStepMinutes;

        for (var minutes = (int)zone.MinDurationMinutes;
            (zone.MaxDurationMinutes is not { } max || minutes <= max) && now.AddMinutes(minutes - step) < paidHoursEnd;
            minutes += step)
        {
            var end = now.AddMinutes(minutes);
            var price = Money.CreateRounded(tariff.PricePerHour * minutes / 60m, zone.Currency);

            durations.Add(new DurationOption(
                (short)minutes,
                price,
                end > paidHoursEnd ? paidHoursEnd : end,
                end > paidHoursEnd,
                dayTicket is not null && price.Amount > dayTicket.Price.Amount));
        }

        return durations;
    }

    private static DateTimeOffset? FindNextPaidStart(Zone zone, DateTime local)
    {
        for (var day = 0; day < DaysToSearchForPaidHours; day++)
        {
            var date = local.Date.AddDays(day);
            var starts = zone.Tariffs
                .Where(t => t.DaysOfWeek.HasFlag(ToTariffDay(date.DayOfWeek)))
                .Select(t => date + t.StartTime.ToTimeSpan())
                .Where(start => start > local)
                .Order()
                .ToList();

            if (starts.Count > 0)
            {
                return ToOffset(starts[0]);
            }
        }

        return null;
    }

    private static DateTimeOffset ToOffset(DateTime local) => new(local, LocalTimeZone.GetUtcOffset(local));

    private static TariffDays ToTariffDay(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => TariffDays.Monday,
        DayOfWeek.Tuesday => TariffDays.Tuesday,
        DayOfWeek.Wednesday => TariffDays.Wednesday,
        DayOfWeek.Thursday => TariffDays.Thursday,
        DayOfWeek.Friday => TariffDays.Friday,
        DayOfWeek.Saturday => TariffDays.Saturday,
        _ => TariffDays.Sunday,
    };
}

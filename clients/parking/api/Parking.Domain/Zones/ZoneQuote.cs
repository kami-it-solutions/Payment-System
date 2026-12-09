using Parking.Domain.Common;

namespace Parking.Domain.Zones;

public sealed record DurationOption(
    short Minutes, Money Price, DateTimeOffset EndsAt, bool EndsAtPaidHoursEnd, bool OfferDayTicket);

public sealed record DayTicketOption(Money Price, DateTimeOffset EndsAt);

public sealed record ZoneQuote(
    string Currency,
    short StepMinutes,
    IReadOnlyList<DurationOption> Durations,
    DayTicketOption? DayTicket,
    DateTimeOffset? FreeUntil,
    DateTimeOffset? PaidHoursEnd)
{
    public bool IsPaidNow => Durations.Count > 0;

    public DurationOption? FindDuration(int minutes) => Durations.FirstOrDefault(d => d.Minutes == minutes);
}

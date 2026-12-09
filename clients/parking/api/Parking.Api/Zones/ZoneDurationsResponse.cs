namespace Parking.Api.Zones;

internal sealed record ZoneDurationsResponse(
    Guid ZoneId,
    string Currency,
    int StepMinutes,
    IReadOnlyList<DurationResponse> Durations,
    DayTicketResponse? DayTicket,
    DateTimeOffset? FreeUntil);

internal sealed record DurationResponse(
    int Minutes, string Price, DateTimeOffset EndsAt, bool EndsAtPaidHoursEnd, bool OfferDayTicket);

internal sealed record DayTicketResponse(string Price, DateTimeOffset EndsAt);

using Parking.Application.Zones.GetZoneDurations;
using Parking.Application.Zones.ListZones;

namespace Parking.Api.Zones;

internal static class ZoneEndpoints
{
    public static IEndpointRouteBuilder MapZoneEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/", ListAsync);
        app.MapGet("/{zoneId:guid}/durations", GetDurationsAsync);

        return app;
    }

    private static async Task<IResult> ListAsync(ListZonesHandler handler, CancellationToken cancellationToken)
    {
        var zones = await handler.HandleAsync(cancellationToken);
        return TypedResults.Ok(zones.Select(z => new ZoneResponse(z.Id, z.Name, z.Kind.ToString(), z.Currency)));
    }

    // Prices depend on the time of day, so they are never cached.
    private static async Task<IResult> GetDurationsAsync(
        Guid zoneId, GetZoneDurationsHandler handler, HttpContext context, CancellationToken cancellationToken)
    {
        var quote = await handler.HandleAsync(zoneId, cancellationToken);
        if (quote is null)
        {
            return ApiErrors.Problem(StatusCodes.Status404NotFound, ApiErrors.ZoneNotFound);
        }

        context.Response.Headers.CacheControl = "no-store";

        return TypedResults.Ok(new ZoneDurationsResponse(
            zoneId,
            quote.Currency,
            quote.StepMinutes,
            [.. quote.Durations.Select(d => new DurationResponse(
                d.Minutes, d.Price.FormatAmount(), d.EndsAt, d.EndsAtPaidHoursEnd, d.OfferDayTicket))],
            quote.DayTicket is { } dayTicket ? new DayTicketResponse(dayTicket.Price.FormatAmount(), dayTicket.EndsAt) : null,
            quote.FreeUntil));
    }
}

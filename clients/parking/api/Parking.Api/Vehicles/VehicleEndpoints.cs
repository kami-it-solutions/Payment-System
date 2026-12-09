using Parking.Application.Users;
using Parking.Application.Vehicles.ListVehicles;

namespace Parking.Api.Vehicles;

internal static class VehicleEndpoints
{
    public static IEndpointRouteBuilder MapVehicleEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/", ListAsync);

        return app;
    }

    private static async Task<IResult> ListAsync(ListVehiclesHandler handler, CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(DemoUser.Id, cancellationToken));
}

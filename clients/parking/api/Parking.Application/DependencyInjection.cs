using Microsoft.Extensions.DependencyInjection;
using Parking.Application.Orders.CreateOrder;
using Parking.Application.Vehicles.ListVehicles;
using Parking.Application.Zones.GetZoneDurations;
using Parking.Application.Zones.ListZones;

namespace Parking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ListZonesHandler>();
        services.AddScoped<GetZoneDurationsHandler>();
        services.AddScoped<ListVehiclesHandler>();
        services.AddScoped<CreateOrderHandler>();

        return services;
    }
}

using Microsoft.Extensions.DependencyInjection;
using Parking.Application.Orders.CreateOrder;
using Parking.Application.Orders.GetOrderStatus;
using Parking.Application.Payments.ApplyPaymentResult;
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
        services.AddScoped<GetOrderStatusHandler>();
        services.AddScoped<ApplyPaymentResultHandler>();

        return services;
    }
}

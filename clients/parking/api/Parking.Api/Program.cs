using Parking.Api.Authentication;
using Parking.Api.Orders;
using Parking.Api.Psp;
using Parking.Api.Vehicles;
using Parking.Api.Zones;
using Parking.Application;
using Parking.Infrastructure;
using Parking.Infrastructure.Psp;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();
builder.Services.AddApplication();
builder.Services.AddPspClient();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddPspWebhookAuthentication();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapGroup("/api/zones").MapZoneEndpoints();
app.MapGroup("/api/vehicles").MapVehicleEndpoints();
app.MapGroup("/api/orders").MapOrderEndpoints();
app.MapGroup("/api/psp")
    .RequireAuthorization(PspWebhookAuthentication.PolicyName)
    .MapPspWebhookEndpoints();

app.Run();

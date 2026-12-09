using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Parking.Infrastructure;
using Parking.Migrator.Seeding;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();
builder.Services.AddOptions<SeedOptions>().BindConfiguration(SeedOptions.SectionName);
builder.Services.AddScoped<DevelopmentSeeder>();

using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();

var dbContext = scope.ServiceProvider.GetRequiredService<ParkingDbContext>();
await dbContext.Database.MigrateAsync();

if (scope.ServiceProvider.GetRequiredService<IOptions<SeedOptions>>().Value.Enabled)
{
    await scope.ServiceProvider.GetRequiredService<DevelopmentSeeder>().SeedAsync(CancellationToken.None);
}

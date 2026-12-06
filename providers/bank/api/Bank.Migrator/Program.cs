using Bank.Infrastructure;
using Bank.Migrator.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOptions<SeedOptions>().BindConfiguration(SeedOptions.SectionName);
builder.Services.AddScoped<DevelopmentSeeder>();
builder.Services.AddSingleton<TestCardPrinter>();

using var host = builder.Build();

if (args is ["print-test-cards"])
{
    host.Services.GetRequiredService<TestCardPrinter>().Print(Console.Out);
    return;
}
await using var scope = host.Services.CreateAsyncScope();

var dbContext = scope.ServiceProvider.GetRequiredService<BankDbContext>();
await dbContext.Database.MigrateAsync();

if (scope.ServiceProvider.GetRequiredService<IOptions<SeedOptions>>().Value.Enabled)
{
    await scope.ServiceProvider.GetRequiredService<DevelopmentSeeder>().SeedAsync(CancellationToken.None);
}

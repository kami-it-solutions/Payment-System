using Microsoft.EntityFrameworkCore;
using Parking.Infrastructure;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Parking.IntegrationTests.PostgresFixture))]

namespace Parking.IntegrationTests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18").Build();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public ParkingDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ParkingDbContext>()
            .UseNpgsql(_container.GetConnectionString(), npgsql => npgsql.EnableRetryOnFailure())
            .UseSnakeCaseNamingConvention()
            .Options);

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}

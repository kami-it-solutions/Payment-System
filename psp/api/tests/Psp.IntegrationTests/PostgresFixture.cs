using Microsoft.EntityFrameworkCore;
using Psp.Domain.PaymentMethods;
using Psp.Infrastructure;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Psp.IntegrationTests.PostgresFixture))]

namespace Psp.IntegrationTests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18").Build();

    public Guid CardMethodId { get; } = Guid.NewGuid();
    public Guid IpsQrMethodId { get; } = Guid.NewGuid();
    public Guid DisabledMethodId { get; } = Guid.NewGuid();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        await using var db = CreateContext();
        await db.Database.MigrateAsync();

        db.Add(new PaymentMethod { Id = CardMethodId, Code = PaymentMethodCodes.Card, Name = "Card", Enabled = true });
        db.Add(new PaymentMethod { Id = IpsQrMethodId, Code = PaymentMethodCodes.IpsQr, Name = "IPS QR", Enabled = true });
        db.Add(new PaymentMethod { Id = DisabledMethodId, Code = "paypal", Name = "PayPal", Enabled = false });
        await db.SaveChangesAsync();
    }

    public PspDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<PspDbContext>()
            .UseNpgsql(_container.GetConnectionString(), npgsql => npgsql.EnableRetryOnFailure())
            .UseSnakeCaseNamingConvention()
            .Options);

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}

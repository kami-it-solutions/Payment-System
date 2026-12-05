using Bank.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Bank.Migrator;

// Used only by dotnet ef, which needs a context without the Aspire connection string.
public sealed class BankDbContextFactory : IDesignTimeDbContextFactory<BankDbContext>
{
    public BankDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<BankDbContext>()
            .UseNpgsql("Host=localhost;Database=bankdb")
            .UseSnakeCaseNamingConvention()
            .Options);
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Psp.Infrastructure;

namespace Psp.Migrator;

// Used only by dotnet ef, which needs a context without the Aspire connection string.
public sealed class PspDbContextFactory : IDesignTimeDbContextFactory<PspDbContext>
{
    public PspDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PspDbContext>()
            .UseNpgsql("Host=localhost;Database=pspdb")
            .UseSnakeCaseNamingConvention()
            .Options);
}

using Microsoft.EntityFrameworkCore;

namespace Psp.Infrastructure;

public sealed class PspDbContext(DbContextOptions<PspDbContext> options)
    : DbContext(options);

using Microsoft.EntityFrameworkCore;

namespace Bank.Infrastructure;

public sealed class BankDbContext(DbContextOptions<BankDbContext> options)
    : DbContext(options);

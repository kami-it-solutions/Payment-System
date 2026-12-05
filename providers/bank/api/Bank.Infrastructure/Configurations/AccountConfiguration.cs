using Bank.Domain.Issuing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bank.Infrastructure.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_account_available_balance_not_negative", "available_balance >= 0"));

        builder.Property(a => a.AccountNumber).HasMaxLength(18).IsFixedLength();
        builder.Property(a => a.Currency).HasMaxLength(3).IsFixedLength();

        builder.HasIndex(a => a.AccountNumber).IsUnique();

        builder.HasOne<Customer>().WithMany().HasForeignKey(a => a.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}

using System.Text;
using Bank.Application.Acquiring;
using Bank.Application.Issuing;
using Bank.Domain.Acquiring;
using Bank.Domain.Issuing;
using Bank.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bank.Migrator.Seeding;

internal sealed class DevelopmentSeeder(
    BankDbContext dbContext,
    IPanHasher panHasher,
    IPspSecretProtector secretProtector,
    TimeProvider timeProvider,
    IOptions<SeedOptions> options)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        if (!await dbContext.Set<Psp>().AnyAsync(p => p.Id == SeedData.PspId, cancellationToken))
        {
            AddBaseData(now);
        }

        var keyId = options.Value.PspKeyId
            ?? throw new InvalidOperationException("Seed:PspKeyId is required for seeding.");
        if (!await dbContext.Set<PspCredential>().AnyAsync(c => c.KeyId == keyId, cancellationToken))
        {
            AddPspCredential(keyId, now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private void AddBaseData(DateTimeOffset now)
    {
        var pspBaseUrl = options.Value.PspBaseUrl
            ?? throw new InvalidOperationException("Seed:PspBaseUrl is required for seeding.");

        dbContext.Add(new Psp
        {
            Id = SeedData.PspId,
            Name = SeedData.PspName,
            CallbackUrl = new Uri(pspBaseUrl, SeedData.PspCallbackPath).ToString(),
            ReturnUrl = new Uri(pspBaseUrl, SeedData.PspReturnPath).ToString(),
            CreatedAt = now,
        });

        dbContext.Add(new Customer { Id = SeedData.MerchantCustomerId, FullName = SeedData.MerchantCustomerName, CreatedAt = now });
        dbContext.Add(Account.Open(SeedData.MerchantAccountId, SeedData.MerchantCustomerId, SeedData.MerchantAccountNumber, "RSD", 0m, now));
        dbContext.Add(new Merchant
        {
            Id = SeedData.MerchantId,
            PspId = SeedData.PspId,
            AccountId = SeedData.MerchantAccountId,
            MerchantId = SeedData.MerchantExternalId,
            Name = SeedData.MerchantName,
            CreatedAt = now,
        });

        foreach (var cardholder in SeedData.Cardholders)
        {
            dbContext.Add(new Customer { Id = cardholder.CustomerId, FullName = cardholder.FullName, CreatedAt = now });
            dbContext.Add(Account.Open(
                cardholder.AccountId, cardholder.CustomerId, cardholder.AccountNumber, cardholder.Currency, cardholder.Balance, now));
            dbContext.Add(new Card
            {
                Id = cardholder.CardId,
                AccountId = cardholder.AccountId,
                Brand = cardholder.Brand,
                PanHash = panHasher.Hash(cardholder.Pan),
                PanFirst6 = cardholder.Pan[..6],
                PanLast4 = cardholder.Pan[^4..],
                ExpiryMonth = cardholder.ExpiryMonth,
                ExpiryYear = cardholder.ExpiryYear,
                HolderName = cardholder.HolderName,
                CreatedAt = now,
            });
        }
    }

    private void AddPspCredential(string keyId, DateTimeOffset now)
    {
        var secret = options.Value.PspSecret
            ?? throw new InvalidOperationException("Seed:PspSecret is required for seeding.");

        dbContext.Add(new PspCredential
        {
            Id = SeedData.PspCredentialId,
            PspId = SeedData.PspId,
            KeyId = keyId,
            EncryptedSecret = secretProtector.Protect(keyId, Encoding.UTF8.GetBytes(secret)),
            CreatedAt = now,
        });
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Psp.Application.Merchants;
using Psp.Domain.Merchants;
using Psp.Domain.PaymentMethods;
using Psp.Infrastructure;
using Psp.PaymentMethods.Card;

namespace Psp.Migrator.Seeding;

internal sealed class DevelopmentSeeder(
    PspDbContext dbContext,
    IApiKeyHasher apiKeyHasher,
    TimeProvider timeProvider,
    IOptions<SeedOptions> options)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        if (!await dbContext.Set<Client>().AnyAsync(c => c.Id == SeedData.ClientId, cancellationToken))
        {
            AddBaseData(now);
        }

        var keyId = options.Value.ParkingKeyId
            ?? throw new InvalidOperationException("Seed:ParkingKeyId is required for seeding.");
        if (!await dbContext.Set<ApiKey>().AnyAsync(k => k.KeyId == keyId, cancellationToken))
        {
            AddParkingApiKey(keyId, now);
        }

        if (!await dbContext.Set<CardMerchantConfig>().AnyAsync(c => c.MerchantId == SeedData.MerchantId, cancellationToken))
        {
            dbContext.Add(new CardMerchantConfig
            {
                MerchantId = SeedData.MerchantId,
                BankMerchantId = SeedData.BankMerchantId,
                UpdatedAt = now,
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private void AddBaseData(DateTimeOffset now)
    {
        var parkingBaseUrl = options.Value.ParkingBaseUrl
            ?? throw new InvalidOperationException("Seed:ParkingBaseUrl is required for seeding.");
        var returnUrl = new Uri(parkingBaseUrl, SeedData.ParkingReturnPath).ToString();

        dbContext.Add(new PaymentMethod
        {
            Id = SeedData.CardMethodId,
            Code = PaymentMethodCodes.Card,
            Name = SeedData.CardMethodName,
            Enabled = true,
        });
        dbContext.Add(new PaymentMethod
        {
            Id = SeedData.IpsQrMethodId,
            Code = PaymentMethodCodes.IpsQr,
            Name = SeedData.IpsQrMethodName,
            Enabled = false,
        });

        dbContext.Add(new Client { Id = SeedData.ClientId, Name = SeedData.ClientName, CreatedAt = now });
        dbContext.Add(new Merchant
        {
            Id = SeedData.MerchantId,
            ClientId = SeedData.ClientId,
            DisplayName = SeedData.MerchantDisplayName,
            SuccessUrl = returnUrl,
            FailedUrl = returnUrl,
            ErrorUrl = returnUrl,
            CreatedAt = now,
        });
        dbContext.Add(MerchantPaymentMethod.Subscribe(SeedData.MerchantId, SeedData.CardMethodId, now));
    }

    private void AddParkingApiKey(string keyId, DateTimeOffset now)
    {
        var secret = options.Value.ParkingKeySecret
            ?? throw new InvalidOperationException("Seed:ParkingKeySecret is required for seeding.");

        dbContext.Add(new ApiKey
        {
            Id = SeedData.ParkingApiKeyId,
            MerchantId = SeedData.MerchantId,
            KeyId = keyId,
            SecretHash = apiKeyHasher.Hash(secret),
            CreatedAt = now,
        });
    }
}

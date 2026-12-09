using System.Text;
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
    IWebhookSecretProtector webhookSecretProtector,
    TimeProvider timeProvider,
    IOptions<SeedOptions> options)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var parkingBaseUrl = options.Value.ParkingBaseUrl
            ?? throw new InvalidOperationException("Seed:ParkingBaseUrl is required for seeding.");
        var returnUrl = new Uri(parkingBaseUrl, SeedData.ParkingReturnPath).ToString();
        var webhook = ParkingWebhook();

        if (!await dbContext.Set<Client>().AnyAsync(c => c.Id == SeedData.ClientId, cancellationToken))
        {
            AddBaseData(returnUrl, webhook, now);
        }
        else
        {
            await UpdateReturnUrlsAsync(returnUrl, cancellationToken);
            await UpdateWebhookAsync(webhook, cancellationToken);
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

    private ParkingWebhookSettings ParkingWebhook()
    {
        var parkingApiBaseUrl = options.Value.ParkingApiBaseUrl
            ?? throw new InvalidOperationException("Seed:ParkingApiBaseUrl is required for seeding.");
        var keyId = options.Value.ParkingWebhookKeyId
            ?? throw new InvalidOperationException("Seed:ParkingWebhookKeyId is required for seeding.");
        var secret = options.Value.ParkingWebhookSecret
            ?? throw new InvalidOperationException("Seed:ParkingWebhookSecret is required for seeding.");

        return new ParkingWebhookSettings(
            new Uri(parkingApiBaseUrl, SeedData.ParkingWebhookPath).ToString(),
            keyId,
            webhookSecretProtector.Protect(keyId, Encoding.UTF8.GetBytes(secret)));
    }

    private void AddBaseData(string returnUrl, ParkingWebhookSettings webhook, DateTimeOffset now)
    {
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
            WebhookUrl = webhook.Url,
            WebhookKeyId = webhook.KeyId,
            WebhookSecret = webhook.ProtectedSecret,
            CreatedAt = now,
        });
        dbContext.Add(MerchantPaymentMethod.Subscribe(SeedData.MerchantId, SeedData.CardMethodId, now));
    }

    // The Parking web address can change between AppHost versions, while the seed row stays in the volume.
    private Task<int> UpdateReturnUrlsAsync(string returnUrl, CancellationToken cancellationToken) =>
        dbContext.Set<Merchant>()
            .Where(m => m.Id == SeedData.MerchantId
                && (m.SuccessUrl != returnUrl || m.FailedUrl != returnUrl || m.ErrorUrl != returnUrl))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(m => m.SuccessUrl, returnUrl)
                    .SetProperty(m => m.FailedUrl, returnUrl)
                    .SetProperty(m => m.ErrorUrl, returnUrl),
                cancellationToken);

    // Also fills the webhook of a merchant seeded before webhooks existed.
    private Task<int> UpdateWebhookAsync(ParkingWebhookSettings webhook, CancellationToken cancellationToken) =>
        dbContext.Set<Merchant>()
            .Where(m => m.Id == SeedData.MerchantId && (m.WebhookUrl != webhook.Url || m.WebhookKeyId != webhook.KeyId))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(m => m.WebhookUrl, webhook.Url)
                    .SetProperty(m => m.WebhookKeyId, webhook.KeyId)
                    .SetProperty(m => m.WebhookSecret, webhook.ProtectedSecret),
                cancellationToken);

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

    private sealed record ParkingWebhookSettings(string Url, string KeyId, byte[] ProtectedSecret);
}

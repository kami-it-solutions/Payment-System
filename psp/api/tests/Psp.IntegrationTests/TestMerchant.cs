using System.Text;
using Microsoft.Extensions.Options;
using Psp.Application.Transactions.InitiateTransaction;
using Psp.Domain.Common;
using Psp.Domain.Merchants;
using Psp.Domain.PaymentMethods;
using Psp.Infrastructure.Merchants;
using Psp.PaymentMethods.Card;

namespace Psp.IntegrationTests;

internal sealed class TestMerchant(PostgresFixture database)
{
    public const string DisplayName = "NS Parking System";
    public const string BankMerchantId = "384000000000001";
    public const string SuccessUrl = "https://merchant.test/payment/return?result=success";
    public const string FailedUrl = "https://merchant.test/payment/return?result=failed";
    public const string ErrorUrl = "https://merchant.test/payment/return?result=error";
    public const string WebhookUrl = "https://merchant.test/api/psp/payment-results";
    public const string WebhookKeyId = "psp-webhook-1";
    public const string WebhookSecret = "test-webhook-secret-0123456789-abcdefghijklmnopqrstuvwxyz";

    public static readonly AesGcmWebhookSecretProtector WebhookSecretProtector =
        new(Options.Create(new WebhookKeysOptions { EncryptionKey = "test-webhook-encryption-key-0123456789-abcdefghij" }));

    public Guid MerchantId { get; } = Guid.NewGuid();

    public static async Task<TestMerchant> SeedAsync(
        PostgresFixture database, bool withCardConfig = true, bool withWebhook = true)
    {
        var merchant = new TestMerchant(database);
        var now = DateTimeOffset.UtcNow;
        var clientId = Guid.NewGuid();

        await using var db = database.CreateContext();
        db.Add(new Client { Id = clientId, Name = "Test Client", CreatedAt = now });
        db.Add(new Merchant
        {
            Id = merchant.MerchantId,
            ClientId = clientId,
            DisplayName = DisplayName,
            SuccessUrl = SuccessUrl,
            FailedUrl = FailedUrl,
            ErrorUrl = ErrorUrl,
            WebhookUrl = withWebhook ? WebhookUrl : null,
            WebhookKeyId = withWebhook ? WebhookKeyId : null,
            WebhookSecret = withWebhook
                ? WebhookSecretProtector.Protect(WebhookKeyId, Encoding.UTF8.GetBytes(WebhookSecret))
                : null,
            CreatedAt = now,
        });
        db.Add(MerchantPaymentMethod.Subscribe(merchant.MerchantId, database.CardMethodId, now));
        db.Add(MerchantPaymentMethod.Subscribe(merchant.MerchantId, database.DisabledMethodId, now));
        if (withCardConfig)
        {
            db.Add(new CardMerchantConfig { MerchantId = merchant.MerchantId, BankMerchantId = BankMerchantId, UpdatedAt = now });
        }

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return merchant;
    }

    public async Task<InitiateTransactionResult> InitiateAsync(
        string merchantOrderId, decimal amount, DateTimeOffset? merchantTimestamp = null)
    {
        await using var db = database.CreateContext();
        var handler = new InitiateTransactionHandler(db, TimeProvider.System);
        var command = new InitiateTransactionCommand(
            MerchantId, merchantOrderId, merchantTimestamp ?? DateTimeOffset.UtcNow, Money.Create(amount, "RSD"));

        return await handler.HandleAsync(command, TestContext.Current.CancellationToken);
    }
}

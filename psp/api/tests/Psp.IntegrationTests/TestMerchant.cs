using Psp.Application.Transactions.InitiateTransaction;
using Psp.Domain.Common;
using Psp.Domain.Merchants;
using Psp.Domain.PaymentMethods;
using Psp.PaymentMethods.Card;

namespace Psp.IntegrationTests;

internal sealed class TestMerchant(PostgresFixture database)
{
    public const string DisplayName = "NS Parking System";
    public const string BankMerchantId = "384000000000001";
    private const string ReturnUrl = "https://merchant.test/payment/return";

    public Guid MerchantId { get; } = Guid.NewGuid();

    public static async Task<TestMerchant> SeedAsync(PostgresFixture database, bool withCardConfig = true)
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
            SuccessUrl = ReturnUrl,
            FailedUrl = ReturnUrl,
            ErrorUrl = ReturnUrl,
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

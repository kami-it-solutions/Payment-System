using System.Security.Cryptography;
using Bank.Application.Acquiring.PayWithCard;
using Bank.Application.Issuing;
using Bank.Domain.Acquiring;
using Bank.Domain.Common;
using Bank.Domain.Issuing;
using Bank.Infrastructure.Issuing;
using Microsoft.Extensions.Options;

namespace Bank.IntegrationTests;

internal sealed class TestBank(PostgresFixture database)
{
    public const short ExpiryMonth = 12;
    public const short ExpiryYear = 2030;

    private static readonly IOptions<IssuingKeysOptions> _keys = Options.Create(new IssuingKeysOptions
    {
        PanHashKey = new string('p', IssuingKeysOptions.MinimumKeyLength),
        SecurityCodeKey = new string('s', IssuingKeysOptions.MinimumKeyLength),
    });

    public static readonly HmacPanHasher PanHasher = new(_keys);
    public static readonly HmacSecurityCodeCalculator SecurityCodes = new(_keys);

    public Guid MerchantId { get; } = Guid.NewGuid();
    public Guid AccountId { get; } = Guid.NewGuid();
    public Guid CardId { get; } = Guid.NewGuid();
    public string Pan { get; } = RandomDigits(16);
    public RecordingPspNotifier PspNotifier { get; } = new();

    public CardDetails Card(string? securityCode = null) =>
        new(Pan, ExpiryMonth, ExpiryYear, securityCode ?? SecurityCodes.Calculate(Pan, ExpiryMonth, ExpiryYear));

    public async Task SeedAsync(decimal balance, string currency)
    {
        var now = DateTimeOffset.UtcNow;
        var pspId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var merchantAccountId = Guid.NewGuid();

        await using var db = database.CreateContext();
        db.Add(new Psp
        {
            Id = pspId,
            Name = "PaymentServiceProvider",
            CallbackUrl = "https://psp.test/callback",
            ReturnUrl = "https://psp.test/return",
            CreatedAt = now,
        });
        db.Add(new Customer { Id = customerId, FullName = "Test Customer", CreatedAt = now });
        db.Add(Account.Open(merchantAccountId, customerId, RandomDigits(18), "RSD", 0m, now));
        db.Add(new Merchant
        {
            Id = MerchantId,
            PspId = pspId,
            AccountId = merchantAccountId,
            MerchantId = RandomDigits(15),
            Name = "NS Parking System",
            CreatedAt = now,
        });
        db.Add(Account.Open(AccountId, customerId, RandomDigits(18), currency, balance, now));
        db.Add(new Card
        {
            Id = CardId,
            AccountId = AccountId,
            Brand = CardBrand.Visa,
            PanHash = PanHasher.Hash(Pan),
            PanFirst6 = Pan[..6],
            PanLast4 = Pan[^4..],
            ExpiryMonth = ExpiryMonth,
            ExpiryYear = ExpiryYear,
            HolderName = "TEST CUSTOMER",
            CreatedAt = now,
        });
        await db.SaveChangesAsync();
    }

    public async Task<Guid> OpenPaymentAsync(decimal amount, DateTimeOffset? openedAt = null)
    {
        var at = openedAt ?? DateTimeOffset.UtcNow;
        var request = PaymentRequest.Open(
            Guid.NewGuid(), MerchantId, RandomDigits(6), at, Money.Create(amount, "RSD"), "NS Parking System", at);

        await using var db = database.CreateContext();
        db.Add(request);
        await db.SaveChangesAsync();
        return request.Id;
    }

    public async Task<PayWithCardResult> PayAsync(Guid paymentId, CardDetails card)
    {
        await using var db = database.CreateContext();
        var handler = new PayWithCardHandler(
            db, new CardAuthorizer(db, PanHasher, SecurityCodes), PspNotifier, TimeProvider.System);
        return await handler.HandleAsync(paymentId, card, CancellationToken.None);
    }

    private static string RandomDigits(int length) =>
        string.Concat(Enumerable.Range(0, length).Select(_ => (char)('0' + RandomNumberGenerator.GetInt32(10))));
}

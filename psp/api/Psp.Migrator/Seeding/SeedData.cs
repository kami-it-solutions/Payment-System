namespace Psp.Migrator.Seeding;

internal static class SeedData
{
    public static readonly Guid CardMethodId = new("4e1c7b52-9a3d-4f86-b0e2-6d5a8c13f7e9");
    public const string CardMethodName = "Card";
    public static readonly Guid IpsQrMethodId = new("8b2f6d14-c7e5-4a39-9d01-3f7e2a58b6c4");
    public const string IpsQrMethodName = "IPS QR";

    public static readonly Guid ClientId = new("d3a95e27-61b4-4c8f-a7d2-0e9b4f6c18a5");
    public const string ClientName = "NS Parking System d.o.o.";
    public static readonly Guid MerchantId = new("6f8c2a91-3e5d-4b07-8c64-a1d9e7b2053f");
    public const string MerchantDisplayName = "NS Parking System";
    public const string ParkingReturnPath = "/payment/return";
    public const string ParkingWebhookPath = "/api/psp/payment-results";
    public static readonly Guid ParkingApiKeyId = new("a7e40c3b-5d92-4f18-b6a3-2c8e91d4f075");
    public const string BankMerchantId = "384000000000001";
}

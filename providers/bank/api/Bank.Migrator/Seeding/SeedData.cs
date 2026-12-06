using Bank.Domain.Issuing;

namespace Bank.Migrator.Seeding;

internal sealed record SeedCardholder(
    Guid CustomerId,
    string FullName,
    Guid AccountId,
    string AccountNumber,
    string Currency,
    decimal Balance,
    Guid CardId,
    CardBrand Brand,
    string Pan,
    short ExpiryMonth,
    short ExpiryYear,
    string HolderName);

internal static class SeedData
{
    public static readonly Guid PspId = new("23f3c587-f384-4cc7-9ddf-846d045120d5");
    public const string PspName = "PaymentServiceProvider";
    public const string PspCallbackPath = "/api/bank/payment-results";
    public const string PspReturnPath = "/bank/return";
    public static readonly Guid PspCredentialId = new("5d0f6a8e-3b1c-4f27-9e4a-7c2b8d1e6f30");

    public static readonly Guid MerchantCustomerId = new("a05dd6d1-3726-476c-91d2-896f9a54beca");
    public const string MerchantCustomerName = "NS Parking System d.o.o.";
    public static readonly Guid MerchantAccountId = new("b2bf9148-ac83-4a5a-b0fd-49738f7f52a2");
    public const string MerchantAccountNumber = "384000000000100188";
    public static readonly Guid MerchantId = new("c2561a3e-5010-416a-a542-683361882330");
    public const string MerchantExternalId = "384000000000001";
    public const string MerchantName = "NS Parking System";

    public static readonly IReadOnlyList<SeedCardholder> Cardholders =
    [
        new(
            new("fd243ac7-4b18-4c39-9659-7c854569fb51"), "Marko Petrović",
            new("be64064c-1db0-4b96-bcac-6f72d7f126f9"), "384000000000200195", "RSD", 50_000m,
            new("93889927-a074-4303-9617-01302f9d1202"), CardBrand.Visa, "4538170000000012", 12, 2028, "MARKO PETROVIC"),
        new(
            new("ac8a2842-f13f-4521-9b77-453e082058f8"), "Jelena Jovanović",
            new("a35d9016-4386-4880-bf92-3f380ffeb75e"), "384000000000200292", "EUR", 300m,
            new("b184380f-3251-46df-adf7-36467686b89a"), CardBrand.Mastercard, "5384170000000014", 6, 2027, "JELENA JOVANOVIC"),
        new(
            new("c0eee8ae-94af-4ee2-9b46-283056d16bba"), "Nikola Nikolić",
            new("c6b8dfd2-f4ae-49a8-bbde-45bb1b93569d"), "384000000000200389", "RSD", 80m,
            new("69f61dff-17a8-49a5-96ad-ad572438916f"), CardBrand.DinaCard, "9891380000000017", 9, 2029, "NIKOLA NIKOLIC"),
    ];
}

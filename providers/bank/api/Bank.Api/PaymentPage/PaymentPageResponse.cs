namespace Bank.Api.PaymentPage;

internal sealed record PaymentPageResponse(
    string MerchantDisplayName, string PspName, string Amount, string Currency, string State, DateTimeOffset ExpiresAt, Uri ReturnUrl);

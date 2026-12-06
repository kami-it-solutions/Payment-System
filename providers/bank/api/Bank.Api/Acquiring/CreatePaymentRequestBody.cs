namespace Bank.Api.Acquiring;

internal sealed record CreatePaymentRequestBody(
    string? MerchantId, string? Amount, string? Currency, string? Stan, DateTimeOffset? PspTimestamp, string? MerchantDisplayName);

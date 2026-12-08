namespace Psp.Api.Transactions;

internal sealed record InitiateTransactionBody(
    string? MerchantOrderId, DateTimeOffset? MerchantTimestamp, string? Amount, string? Currency);

namespace Psp.Api.Transactions;

internal sealed record InitiateTransactionResponse(Guid TransactionId, Uri CheckoutUrl, DateTimeOffset ExpiresAt);

using Psp.Domain.Common;

namespace Psp.Application.Transactions.InitiateTransaction;

public sealed record InitiateTransactionCommand(
    Guid MerchantId, string MerchantOrderId, DateTimeOffset MerchantTimestamp, Money Amount);

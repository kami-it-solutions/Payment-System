using Parking.Domain.Common;

namespace Parking.Application.Payments;

public sealed record PspTransactionRequest(string MerchantOrderId, DateTimeOffset MerchantTimestamp, Money Amount);

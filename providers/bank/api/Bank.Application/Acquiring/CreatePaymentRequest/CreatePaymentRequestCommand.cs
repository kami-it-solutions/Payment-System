using Bank.Domain.Common;

namespace Bank.Application.Acquiring.CreatePaymentRequest;

public sealed record CreatePaymentRequestCommand(
    Guid PspId, string MerchantId, string Stan, DateTimeOffset PspTimestamp, Money Amount, string MerchantDisplayName);

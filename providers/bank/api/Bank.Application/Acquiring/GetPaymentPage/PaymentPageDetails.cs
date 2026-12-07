using Bank.Domain.Common;

namespace Bank.Application.Acquiring.GetPaymentPage;

public sealed record PaymentPageDetails(
    string MerchantDisplayName, string PspName, Money Amount, PaymentPageState State, DateTimeOffset ExpiresAt, string PspReturnUrl);

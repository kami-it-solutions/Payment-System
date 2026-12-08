namespace Psp.PaymentMethods.Card.Bank;

internal sealed record BankPaymentRequest(
    string MerchantId, string Amount, string Currency, string Stan, DateTimeOffset PspTimestamp, string MerchantDisplayName);

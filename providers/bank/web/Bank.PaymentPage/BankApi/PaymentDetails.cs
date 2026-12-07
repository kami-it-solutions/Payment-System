using System.Text.Json.Serialization;

namespace Bank.PaymentPage.BankApi;

internal sealed record PaymentDetails(
    string MerchantDisplayName, string PspName, string Amount, string Currency, PaymentState State, DateTimeOffset ExpiresAt, Uri ReturnUrl);

[JsonConverter(typeof(JsonStringEnumConverter<PaymentState>))]
internal enum PaymentState
{
    Open,
    Expired,
    Used,
}

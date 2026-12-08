namespace Psp.Api.Checkout;

internal sealed record CheckoutResponse(
    string MerchantDisplayName,
    string Amount,
    string Currency,
    string State,
    DateTimeOffset ExpiresAt,
    IReadOnlyList<string> PaymentMethods);

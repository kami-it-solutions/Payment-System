using Psp.Domain.Common;

namespace Psp.Application.Checkout.GetCheckout;

public sealed record CheckoutDetails(
    string MerchantDisplayName, Money Amount, CheckoutState State, DateTimeOffset ExpiresAt, IReadOnlyList<string> PaymentMethods);

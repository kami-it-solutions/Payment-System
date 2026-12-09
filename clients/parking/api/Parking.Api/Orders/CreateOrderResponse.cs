namespace Parking.Api.Orders;

internal sealed record CreateOrderResponse(Guid OrderId, Uri CheckoutUrl);

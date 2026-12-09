using Parking.Domain.Common;

namespace Parking.Application.Orders.CreateOrder;

public enum CreateOrderOutcome
{
    Created,
    AlreadyExists,
    ZoneNotFound,
    VehicleNotFound,
    OutsidePaidHours,
    DurationNotAllowed,
    PriceChanged,
    ActiveSessionExists,
    IdempotencyConflict,
    ProviderUnavailable,
    ProviderError,
}

public sealed record CreateOrderResult(
    CreateOrderOutcome Outcome, Guid OrderId = default, Uri? CheckoutUrl = null, Money? CurrentPrice = null)
{
    public static readonly CreateOrderResult ZoneNotFound = new(CreateOrderOutcome.ZoneNotFound);
    public static readonly CreateOrderResult VehicleNotFound = new(CreateOrderOutcome.VehicleNotFound);
    public static readonly CreateOrderResult OutsidePaidHours = new(CreateOrderOutcome.OutsidePaidHours);
    public static readonly CreateOrderResult DurationNotAllowed = new(CreateOrderOutcome.DurationNotAllowed);
    public static readonly CreateOrderResult ActiveSessionExists = new(CreateOrderOutcome.ActiveSessionExists);
    public static readonly CreateOrderResult IdempotencyConflict = new(CreateOrderOutcome.IdempotencyConflict);
    public static readonly CreateOrderResult ProviderUnavailable = new(CreateOrderOutcome.ProviderUnavailable);
    public static readonly CreateOrderResult ProviderError = new(CreateOrderOutcome.ProviderError);

    public static CreateOrderResult PriceChanged(Money currentPrice) =>
        new(CreateOrderOutcome.PriceChanged, CurrentPrice: currentPrice);
}

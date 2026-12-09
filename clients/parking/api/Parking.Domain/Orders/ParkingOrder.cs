using Parking.Domain.Common;

namespace Parking.Domain.Orders;

public sealed class ParkingOrder
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(20);

    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public OrderType Type { get; init; }
    public OrderPricing Pricing { get; init; }
    public Guid VehicleId { get; init; }
    public required string Plate { get; init; }
    public Guid ZoneId { get; init; }
    public short DurationMinutes { get; init; }
    public required Money Amount { get; init; }
    public required string MerchantOrderId { get; init; }
    public required string IdempotencyKey { get; init; }
    public Guid? PspTransactionId { get; private set; }
    public string? CheckoutUrl { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }

    public static ParkingOrder CreateNewSession(
        Guid id,
        Guid userId,
        string idempotencyKey,
        Guid vehicleId,
        string plate,
        Guid zoneId,
        OrderPricing pricing,
        short durationMinutes,
        Money amount,
        DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationMinutes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount.Amount);

        return new ParkingOrder
        {
            Id = id,
            UserId = userId,
            Type = OrderType.NewSession,
            Pricing = pricing,
            VehicleId = vehicleId,
            Plate = plate,
            ZoneId = zoneId,
            DurationMinutes = durationMinutes,
            Amount = amount,
            MerchantOrderId = Guid.NewGuid().ToString(),
            IdempotencyKey = idempotencyKey,
            Status = OrderStatus.Pending,
            ExpiresAt = now + Lifetime,
            CreatedAt = now,
        };
    }

    public bool IsPendingPast(DateTimeOffset now) => Status == OrderStatus.Pending && now >= ExpiresAt;

    public void AttachCheckout(Guid pspTransactionId, Uri checkoutUrl)
    {
        PspTransactionId = pspTransactionId;
        CheckoutUrl = checkoutUrl.ToString();
    }

    public void MarkError()
    {
        if (Status == OrderStatus.Pending)
        {
            Status = OrderStatus.Error;
        }
    }

    // A later reconciliation asks the PSP first. Until then a late success is caught by the activation guard and refunded.
    public void Expire()
    {
        if (Status == OrderStatus.Pending)
        {
            Status = OrderStatus.Expired;
        }
    }
}

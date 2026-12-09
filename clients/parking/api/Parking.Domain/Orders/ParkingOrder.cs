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
    public Guid? SessionId { get; private set; }
    public string? GlobalTransactionId { get; private set; }
    public DateTimeOffset? PaidAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public bool IsCompleted => CompletedAt is not null;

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

    // The PSP result is final. An order that Parking expired still takes it, because the visitor may have paid in an old tab.
    public void Complete(
        OrderStatus status, string? globalTransactionId, DateTimeOffset? paidAt, DateTimeOffset now, Guid? sessionId = null)
    {
        if (IsCompleted)
        {
            throw new InvalidOperationException("The order already has its payment result.");
        }

        Status = status;
        SessionId = sessionId;
        GlobalTransactionId = globalTransactionId;
        PaidAt = paidAt;
        CompletedAt = now;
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

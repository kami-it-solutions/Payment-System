namespace Parking.Domain.Orders;

public enum OrderStatus
{
    Pending,
    Paid,
    Failed,
    Error,
    Expired,
    RefundPending,
}

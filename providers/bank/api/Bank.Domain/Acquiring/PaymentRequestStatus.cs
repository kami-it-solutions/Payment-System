namespace Bank.Domain.Acquiring;

public enum PaymentRequestStatus
{
    Open,
    Processing,
    Approved,
    Declined,
    Expired,
    Error,
}

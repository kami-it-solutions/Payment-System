namespace Parking.Domain.Refunds;

public static class RefundReasons
{
    public const string ActiveSessionExists = "ACTIVE_SESSION_EXISTS";
    public const string PaidHoursEnded = "PAID_HOURS_ENDED";
    public const string AmountMismatch = "AMOUNT_MISMATCH";
}

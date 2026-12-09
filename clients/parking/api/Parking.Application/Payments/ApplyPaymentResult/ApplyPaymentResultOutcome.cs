namespace Parking.Application.Payments.ApplyPaymentResult;

public enum ApplyPaymentResultOutcome
{
    Applied,
    AlreadyApplied,
    Conflict,
    OrderNotFound,
}

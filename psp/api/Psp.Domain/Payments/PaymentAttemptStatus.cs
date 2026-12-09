namespace Psp.Domain.Payments;

public enum PaymentAttemptStatus
{
    Started,
    Redirected,
    Succeeded,
    Failed,
    Error,
}

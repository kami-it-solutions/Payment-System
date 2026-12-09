namespace Parking.Application.Payments;

public enum PspTransactionOutcome
{
    Initiated,
    Unavailable,
    Rejected,
}

public sealed record PspTransactionResult(
    PspTransactionOutcome Outcome, Guid TransactionId, Uri? CheckoutUrl, int? StatusCode, string? ErrorCode)
{
    public static readonly PspTransactionResult Unavailable = new(PspTransactionOutcome.Unavailable, Guid.Empty, null, null, null);

    public static PspTransactionResult Initiated(Guid transactionId, Uri checkoutUrl) =>
        new(PspTransactionOutcome.Initiated, transactionId, checkoutUrl, null, null);

    public static PspTransactionResult Rejected(int statusCode, string? errorCode) =>
        new(PspTransactionOutcome.Rejected, Guid.Empty, null, statusCode, errorCode);
}

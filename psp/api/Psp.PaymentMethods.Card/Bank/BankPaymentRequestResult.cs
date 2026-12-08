namespace Psp.PaymentMethods.Card.Bank;

internal enum BankPaymentRequestOutcome
{
    Created,
    Unavailable,
    Rejected,
}

internal sealed record BankPaymentRequestResult(
    BankPaymentRequestOutcome Outcome, Guid? PaymentId, Uri? PaymentUrl, int? StatusCode, string? ErrorCode)
{
    public static readonly BankPaymentRequestResult Unavailable = new(BankPaymentRequestOutcome.Unavailable, null, null, null, null);

    public static BankPaymentRequestResult Created(Guid paymentId, Uri paymentUrl) =>
        new(BankPaymentRequestOutcome.Created, paymentId, paymentUrl, null, null);

    public static BankPaymentRequestResult Rejected(int statusCode, string? errorCode) =>
        new(BankPaymentRequestOutcome.Rejected, null, null, statusCode, errorCode);
}

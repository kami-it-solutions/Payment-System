namespace Psp.Application.Payments.StartPayment;

public enum StartPaymentOutcome
{
    Redirect,
    TransactionNotFound,
    TransactionExpired,
    TransactionAlreadyUsed,
    PaymentAlreadyStarted,
    PaymentMethodNotAvailable,
    ProviderUnavailable,
    ProviderRejected,
}

public sealed record StartPaymentResult(StartPaymentOutcome Outcome, Uri? RedirectUrl)
{
    public static readonly StartPaymentResult TransactionNotFound = new(StartPaymentOutcome.TransactionNotFound, null);
    public static readonly StartPaymentResult TransactionExpired = new(StartPaymentOutcome.TransactionExpired, null);
    public static readonly StartPaymentResult TransactionAlreadyUsed = new(StartPaymentOutcome.TransactionAlreadyUsed, null);
    public static readonly StartPaymentResult PaymentAlreadyStarted = new(StartPaymentOutcome.PaymentAlreadyStarted, null);
    public static readonly StartPaymentResult PaymentMethodNotAvailable = new(StartPaymentOutcome.PaymentMethodNotAvailable, null);
    public static readonly StartPaymentResult ProviderUnavailable = new(StartPaymentOutcome.ProviderUnavailable, null);
    public static readonly StartPaymentResult ProviderRejected = new(StartPaymentOutcome.ProviderRejected, null);

    public static StartPaymentResult Redirect(Uri redirectUrl) => new(StartPaymentOutcome.Redirect, redirectUrl);
}

namespace Psp.Application.Payments;

public enum PaymentUrlOutcome
{
    Received,
    ProviderUnavailable,
    ProviderRejected,
}

public sealed record PaymentUrlResult(PaymentUrlOutcome Outcome, Uri? PaymentUrl)
{
    public static readonly PaymentUrlResult ProviderUnavailable = new(PaymentUrlOutcome.ProviderUnavailable, null);

    public static readonly PaymentUrlResult ProviderRejected = new(PaymentUrlOutcome.ProviderRejected, null);

    public static PaymentUrlResult Received(Uri paymentUrl) => new(PaymentUrlOutcome.Received, paymentUrl);
}

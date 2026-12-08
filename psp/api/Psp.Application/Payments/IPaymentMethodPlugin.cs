namespace Psp.Application.Payments;

// Registered as a keyed service under its payment method code.
public interface IPaymentMethodPlugin
{
    Task<PaymentUrlResult> RequestPaymentUrlAsync(PaymentAttemptDetails attempt, CancellationToken cancellationToken);
}

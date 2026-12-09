namespace Psp.Application.Payments.ReturnToMerchant;

// How long the return waits for a provider result that has not arrived yet.
public sealed record MerchantReturnTiming(TimeSpan Wait, TimeSpan PollInterval)
{
    public static readonly MerchantReturnTiming Default = new(TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(500));
}

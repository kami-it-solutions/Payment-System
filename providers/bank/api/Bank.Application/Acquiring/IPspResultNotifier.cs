namespace Bank.Application.Acquiring;

public interface IPspResultNotifier
{
    Task NotifyAsync(Guid paymentRequestId, CancellationToken cancellationToken);
}

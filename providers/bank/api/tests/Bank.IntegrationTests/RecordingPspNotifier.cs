using System.Collections.Concurrent;
using Bank.Application.Acquiring;

namespace Bank.IntegrationTests;

internal sealed class RecordingPspNotifier : IPspResultNotifier
{
    public ConcurrentQueue<Guid> Notified { get; } = new();

    public Task NotifyAsync(Guid paymentRequestId, CancellationToken cancellationToken)
    {
        Notified.Enqueue(paymentRequestId);
        return Task.CompletedTask;
    }
}

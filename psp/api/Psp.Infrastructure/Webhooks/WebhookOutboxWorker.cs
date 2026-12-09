using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Psp.Infrastructure.Webhooks;

// Looks for due rows every second, and straight away again after a full batch.
internal sealed partial class WebhookOutboxWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<WebhookOutboxWorker> logger) : BackgroundService
{
    private static readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var claimed = 0;
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                claimed = await scope.ServiceProvider.GetRequiredService<WebhookDispatcher>().DeliverDueAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogBatchFailed(logger, exception);
            }

            if (claimed < WebhookDispatcher.BatchSize)
            {
                await Task.Delay(_pollInterval, timeProvider, stoppingToken);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "A webhook delivery batch failed.")]
    private static partial void LogBatchFailed(ILogger logger, Exception exception);
}

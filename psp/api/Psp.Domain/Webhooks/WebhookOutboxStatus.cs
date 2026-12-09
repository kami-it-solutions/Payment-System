namespace Psp.Domain.Webhooks;

public enum WebhookOutboxStatus
{
    Pending,
    Delivered,
    Failed,
}

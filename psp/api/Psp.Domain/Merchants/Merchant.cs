namespace Psp.Domain.Merchants;

public sealed class Merchant
{
    public Guid Id { get; init; }
    public Guid ClientId { get; init; }
    public required string DisplayName { get; init; }
    public MerchantStatus Status { get; private set; }
    public required string SuccessUrl { get; init; }
    public required string FailedUrl { get; init; }
    public required string ErrorUrl { get; init; }
    public string? WebhookUrl { get; init; }
    public string? WebhookKeyId { get; init; }
    public byte[]? WebhookSecret { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

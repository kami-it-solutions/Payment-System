namespace Psp.Domain.Merchants;

public sealed class ApiKey
{
    public Guid Id { get; init; }
    public Guid MerchantId { get; init; }
    public required string KeyId { get; init; }
    public required byte[] SecretHash { get; init; }
    public ApiKeyStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? LastUsedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
}

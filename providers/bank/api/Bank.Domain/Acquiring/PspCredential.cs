namespace Bank.Domain.Acquiring;

public sealed class PspCredential
{
    public Guid Id { get; init; }
    public Guid PspId { get; init; }
    public required string KeyId { get; init; }
    public required byte[] EncryptedSecret { get; init; }
    public PspCredentialStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? RevokedAt { get; private set; }
}

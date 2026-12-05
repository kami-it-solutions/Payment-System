namespace Bank.Domain.Acquiring;

public sealed class Psp
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public required string CallbackUrl { get; init; }
    public required string ReturnUrl { get; init; }
    public PspStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
}

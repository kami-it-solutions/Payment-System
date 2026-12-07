namespace Psp.Domain.Merchants;

public sealed class Client
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public ClientStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
}

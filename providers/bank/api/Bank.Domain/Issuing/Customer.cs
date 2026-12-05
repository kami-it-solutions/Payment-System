namespace Bank.Domain.Issuing;

public sealed class Customer
{
    public Guid Id { get; init; }
    public required string FullName { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

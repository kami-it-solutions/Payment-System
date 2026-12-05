namespace Bank.Domain.Issuing;

public sealed class Account
{
    public Guid Id { get; init; }
    public Guid CustomerId { get; init; }
    public required string AccountNumber { get; init; }
    public required string Currency { get; init; }
    public decimal Balance { get; private set; }
    public decimal AvailableBalance { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
}

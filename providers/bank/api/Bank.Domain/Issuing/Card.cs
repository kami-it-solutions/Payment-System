namespace Bank.Domain.Issuing;

public sealed class Card
{
    public Guid Id { get; init; }
    public Guid AccountId { get; init; }
    public CardBrand Brand { get; init; }
    public required byte[] PanHash { get; init; }
    public required string PanFirst6 { get; init; }
    public required string PanLast4 { get; init; }
    public short ExpiryMonth { get; init; }
    public short ExpiryYear { get; init; }
    public required string HolderName { get; init; }
    public CardStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
}

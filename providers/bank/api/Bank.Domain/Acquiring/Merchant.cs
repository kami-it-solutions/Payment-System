namespace Bank.Domain.Acquiring;

public sealed class Merchant
{
    public Guid Id { get; init; }
    public Guid PspId { get; init; }
    public Guid AccountId { get; init; }
    public required string MerchantId { get; init; }
    public required string Name { get; init; }
    public MerchantStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; init; }
}

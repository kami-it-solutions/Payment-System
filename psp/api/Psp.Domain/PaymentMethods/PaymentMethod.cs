namespace Psp.Domain.PaymentMethods;

public sealed class PaymentMethod
{
    public Guid Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public bool Enabled { get; init; }
}

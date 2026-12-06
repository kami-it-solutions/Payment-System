namespace Bank.Application.Acquiring.CreatePaymentRequest;

public enum CreatePaymentRequestOutcome
{
    Created,
    AlreadyExists,
    UnknownMerchant,
    IdempotencyConflict,
}

public sealed record CreatePaymentRequestResult(CreatePaymentRequestOutcome Outcome, Guid PaymentId)
{
    public static readonly CreatePaymentRequestResult UnknownMerchant = new(CreatePaymentRequestOutcome.UnknownMerchant, Guid.Empty);
    public static readonly CreatePaymentRequestResult IdempotencyConflict = new(CreatePaymentRequestOutcome.IdempotencyConflict, Guid.Empty);

    public static CreatePaymentRequestResult Created(Guid paymentId) => new(CreatePaymentRequestOutcome.Created, paymentId);
    public static CreatePaymentRequestResult AlreadyExists(Guid paymentId) => new(CreatePaymentRequestOutcome.AlreadyExists, paymentId);
}

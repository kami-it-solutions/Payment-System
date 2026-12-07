using Bank.Domain.Acquiring;

namespace Bank.Application.Acquiring.PayWithCard;

public enum PayWithCardOutcome
{
    Completed,
    Expired,
    NotFound,
}

public sealed record PayWithCardResult(
    PayWithCardOutcome Outcome, PaymentRequestStatus? Status, string? ResultCode, Guid? CardId)
{
    public static readonly PayWithCardResult Expired = new(PayWithCardOutcome.Expired, null, null, null);
    public static readonly PayWithCardResult NotFound = new(PayWithCardOutcome.NotFound, null, null, null);

    public static PayWithCardResult Completed(PaymentRequest request) =>
        new(PayWithCardOutcome.Completed, request.Status, request.ResultCode, request.CardId);
}

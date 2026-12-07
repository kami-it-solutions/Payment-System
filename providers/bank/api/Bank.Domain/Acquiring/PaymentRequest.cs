using Bank.Domain.Common;

namespace Bank.Domain.Acquiring;

public sealed class PaymentRequest
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    public Guid Id { get; init; }
    public Guid MerchantId { get; init; }
    public required string Stan { get; init; }
    public DateTimeOffset PspTimestamp { get; init; }
    public required Money Amount { get; init; }
    public required string MerchantDisplayName { get; init; }
    public PaymentRequestStatus Status { get; private set; }
    public string? ResultCode { get; private set; }
    public Guid? CardId { get; private set; }
    public Guid? GlobalTransactionId { get; private set; }
    public DateTimeOffset? AcquirerTimestamp { get; private set; }
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public static PaymentRequest Open(
        Guid id, Guid merchantId, string stan, DateTimeOffset pspTimestamp, Money amount, string merchantDisplayName, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount.Amount);

        return new PaymentRequest
        {
            Id = id,
            MerchantId = merchantId,
            Stan = stan,
            PspTimestamp = pspTimestamp,
            Amount = amount,
            MerchantDisplayName = merchantDisplayName,
            Status = PaymentRequestStatus.Open,
            ExpiresAt = now + Lifetime,
            CreatedAt = now,
        };
    }

    public bool IsExpiredAt(DateTimeOffset now) => Status == PaymentRequestStatus.Open && now >= ExpiresAt;

    public bool IsCompleted =>
        Status is PaymentRequestStatus.Approved or PaymentRequestStatus.Declined or PaymentRequestStatus.Error;

    public bool HasSameTerms(Money amount, string merchantDisplayName) =>
        Amount == amount && MerchantDisplayName == merchantDisplayName;

    public void Approve(Guid cardId, Guid globalTransactionId, DateTimeOffset now) =>
        Complete(PaymentRequestStatus.Approved, null, cardId, globalTransactionId, now);

    public void Decline(string resultCode, Guid? cardId, Guid globalTransactionId, DateTimeOffset now) =>
        Complete(PaymentRequestStatus.Declined, resultCode, cardId, globalTransactionId, now);

    public void Fail(string resultCode, Guid? cardId, Guid globalTransactionId, DateTimeOffset now) =>
        Complete(PaymentRequestStatus.Error, resultCode, cardId, globalTransactionId, now);

    private void Complete(
        PaymentRequestStatus status, string? resultCode, Guid? cardId, Guid globalTransactionId, DateTimeOffset now)
    {
        if (Status != PaymentRequestStatus.Processing)
        {
            throw new InvalidOperationException($"Payment request {Id} is {Status}, not Processing.");
        }

        Status = status;
        ResultCode = resultCode;
        CardId = cardId;
        GlobalTransactionId = globalTransactionId;
        AcquirerTimestamp = now;
        CompletedAt = now;
    }
}

using System.Globalization;

namespace Psp.PaymentMethods.Card;

public sealed class CardPayment
{
    public Guid PaymentAttemptId { get; init; }
    public required string BankMerchantId { get; init; }
    public required string Stan { get; init; }
    public DateTimeOffset PspTimestamp { get; init; }
    public Guid? PaymentId { get; private set; }

    public static CardPayment Create(Guid paymentAttemptId, string bankMerchantId, int stan, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stan, CardModel.StanMinValue);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(stan, CardModel.StanMaxValue);

        return new CardPayment
        {
            PaymentAttemptId = paymentAttemptId,
            BankMerchantId = bankMerchantId,
            Stan = stan.ToString("D6", CultureInfo.InvariantCulture),
            PspTimestamp = ToMicroseconds(now),
        };
    }

    // PostgreSQL and the Bank keep microseconds, so a retry must send exactly the stored value.
    private static DateTimeOffset ToMicroseconds(DateTimeOffset value)
    {
        var utc = value.ToUniversalTime();
        return utc.AddTicks(-(utc.Ticks % 10));
    }
}

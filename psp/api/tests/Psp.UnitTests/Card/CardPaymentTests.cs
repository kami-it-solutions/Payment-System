using Psp.PaymentMethods.Card;

namespace Psp.UnitTests.Card;

public sealed class CardPaymentTests
{
    [Fact]
    public void CreateKeepsSixStanDigitsAndMicroseconds()
    {
        var now = new DateTimeOffset(2026, 12, 8, 11, 15, 30, TimeSpan.FromHours(1)).AddTicks(1_234_567);

        var payment = CardPayment.Create(Guid.NewGuid(), "384000000000001", 42, now);

        Assert.Equal("000042", payment.Stan);
        Assert.Equal(TimeSpan.Zero, payment.PspTimestamp.Offset);
        Assert.Equal(now.UtcDateTime.AddTicks(-7), payment.PspTimestamp.UtcDateTime);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1_000_000)]
    public void CreateRejectsStanOutsideSixDigits(int stan) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => CardPayment.Create(Guid.NewGuid(), "384000000000001", stan, DateTimeOffset.UtcNow));
}

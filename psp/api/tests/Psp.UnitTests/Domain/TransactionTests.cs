using Psp.Domain.Common;
using Psp.Domain.Transactions;

namespace Psp.UnitTests.Domain;

public sealed class TransactionTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    private static Transaction Initiate(decimal amount = 60m) =>
        Transaction.Initiate(Guid.NewGuid(), Guid.NewGuid(), "order-1", _now, Money.Create(amount, "RSD"), _now);

    [Fact]
    public void InitiatedTransactionExpiresAfterFifteenMinutes()
    {
        var transaction = Initiate();

        Assert.Equal(TransactionStatus.Initiated, transaction.Status);
        Assert.Equal(_now.AddMinutes(15), transaction.ExpiresAt);
        Assert.False(transaction.IsExpiredAt(transaction.ExpiresAt.AddTicks(-1)));
        Assert.True(transaction.IsExpiredAt(transaction.ExpiresAt));
    }

    [Fact]
    public void SameTermsMeanTheSameAmountAndCurrency()
    {
        var transaction = Initiate();

        Assert.True(transaction.HasSameTerms(Money.Create(60.00m, "RSD")));
        Assert.False(transaction.HasSameTerms(Money.Create(61m, "RSD")));
        Assert.False(transaction.HasSameTerms(Money.Create(60m, "EUR")));
    }

    [Fact]
    public void InitiateRejectsAZeroAmount() => Assert.Throws<ArgumentOutOfRangeException>(() => Initiate(0m));
}

using Parking.Domain.Common;

namespace Parking.UnitTests.Domain;

public sealed class MoneyTests
{
    [Theory]
    [InlineData("150.00")]
    [InlineData("0.50")]
    [InlineData("999999999999999.99")]
    public void TryParseAcceptsTheCurrencyDecimalPlaces(string text)
    {
        Assert.True(Money.TryParse(text, "RSD", out var money));
        Assert.Equal(text, money.FormatAmount());
        Assert.Equal("RSD", money.Currency);
    }

    [Theory]
    [InlineData("150")]
    [InlineData("150.0")]
    [InlineData("150.000")]
    [InlineData("-1.00")]
    [InlineData("+1.00")]
    [InlineData("01.00")]
    [InlineData("1,00")]
    [InlineData("1e3")]
    [InlineData(" 1.00")]
    [InlineData("1.00\n")]
    [InlineData("1000000000000000.00")]
    public void TryParseRejectsOtherFormats(string text) => Assert.False(Money.TryParse(text, "RSD", out _));

    [Fact]
    public void TryParseRejectsAnUnsupportedCurrency() => Assert.False(Money.TryParse("1.00", "XYZ", out _));

    [Fact]
    public void CreateRejectsMoreDecimalPlacesThanTheCurrencyAllows() =>
        Assert.Throws<ArgumentException>(() => Money.Create(1.005m, "EUR"));

    [Fact]
    public void AmountsWithDifferentScaleAreEqual() =>
        Assert.Equal(Money.Create(150.00m, "RSD"), Money.Create(150.0000m, "RSD"));
}

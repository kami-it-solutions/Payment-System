using System.Globalization;
using Bank.PaymentPage.CardPayment;

namespace Bank.PaymentPage.UnitTests;

public sealed class AmountFormatterTests
{
    private static readonly CultureInfo _serbianLatin = CultureInfo.GetCultureInfo("sr-Latn");

    [Theory]
    [InlineData("60.00", "RSD", "60,00 RSD")]
    [InlineData("1500.00", "RSD", "1.500,00 RSD")]
    [InlineData("1500", "JPY", "1.500 JPY")]
    [InlineData("0.50", "EUR", "0,50 EUR")]
    public void KeepsTheDecimalPlacesTheBankSent(string amount, string currency, string expected)
    {
        Assert.Equal(expected, AmountFormatter.Format(amount, currency, _serbianLatin));
    }
}

using System.Globalization;

namespace Bank.PaymentPage.CardPayment;

internal static class AmountFormatter
{
    // Shows exactly the decimal places the Bank sent, never the culture's default for the currency.
    public static string Format(string amount, string currency, CultureInfo culture)
    {
        var dot = amount.IndexOf('.', StringComparison.Ordinal);
        var places = dot < 0 ? 0 : amount.Length - dot - 1;
        var value = decimal.Parse(amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

        return $"{value.ToString("N" + places.ToString(CultureInfo.InvariantCulture), culture)} {currency}";
    }
}

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Parking.Domain.Common;

public sealed partial record Money
{
    private static readonly Dictionary<string, int> _decimalPlaces = new(StringComparer.Ordinal)
    {
        ["RSD"] = 2,
        ["EUR"] = 2,
        ["USD"] = 2,
    };

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }
    public string Currency { get; }

    public static bool IsSupportedCurrency(string currency) => _decimalPlaces.ContainsKey(currency);

    public static Money Create(decimal amount, string currency)
    {
        if (!_decimalPlaces.TryGetValue(currency, out var places))
        {
            throw new ArgumentException($"Currency {currency} is not supported.", nameof(currency));
        }

        if (decimal.Round(amount, places) != amount)
        {
            throw new ArgumentException($"{currency} allows at most {places} decimal places.", nameof(amount));
        }

        return new Money(amount, currency);
    }

    public static Money CreateRounded(decimal amount, string currency)
    {
        if (!_decimalPlaces.TryGetValue(currency, out var places))
        {
            throw new ArgumentException($"Currency {currency} is not supported.", nameof(currency));
        }

        return new Money(decimal.Round(amount, places, MidpointRounding.AwayFromZero), currency);
    }

    public static bool TryParse(string text, string currency, [NotNullWhen(true)] out Money? money)
    {
        money = null;
        if (!_decimalPlaces.TryGetValue(currency, out var places))
        {
            return false;
        }

        var match = AmountPattern().Match(text);
        if (!match.Success || match.Groups["fraction"].Length != places)
        {
            return false;
        }

        money = new Money(decimal.Parse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture), currency);
        return true;
    }

    public string FormatAmount()
    {
        var places = _decimalPlaces[Currency].ToString(CultureInfo.InvariantCulture);
        return Amount.ToString("F" + places, CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"^(?:0|[1-9][0-9]{0,14})(?:\.(?<fraction>[0-9]+))?\z")]
    private static partial Regex AmountPattern();
}

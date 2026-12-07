using System.Globalization;
using System.Text.RegularExpressions;

namespace Bank.PaymentPage.CardPayment;

internal sealed partial class CardFormValidator(TimeProvider timeProvider)
{
    public const int MaxYearsAhead = 20;
    public const int CardHolderMaxLength = 26;

    public Dictionary<CardField, CardFieldError> Validate(CardFormInput input)
    {
        var errors = new Dictionary<CardField, CardFieldError>();

        Add(errors, CardField.CardNumber, CheckCardNumber(input.CardNumber));
        Add(errors, CardField.Expiry, CheckExpiry(input.Expiry, timeProvider.GetUtcNow()));
        Add(errors, CardField.SecurityCode, CheckSecurityCode(input.SecurityCode));
        Add(errors, CardField.CardHolder, CheckCardHolder(input.CardHolder));

        return errors;
    }

    public static bool PassesLuhn(string digits)
    {
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            var digit = digits[digits.Length - 1 - i] - '0';
            if (i % 2 == 1)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            sum += digit;
        }

        return sum % 10 == 0;
    }

    private static CardFieldError? CheckCardNumber(string? value)
    {
        var digits = value?.Replace(" ", "", StringComparison.Ordinal);
        if (string.IsNullOrEmpty(digits))
        {
            return CardFieldError.Required;
        }

        return CardNumberPattern().IsMatch(digits) && PassesLuhn(digits) ? null : CardFieldError.CardNumberInvalid;
    }

    private static CardFieldError? CheckExpiry(string? value, DateTimeOffset now)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return CardFieldError.Required;
        }

        var match = ExpiryPattern().Match(text);
        if (!match.Success)
        {
            return CardFieldError.ExpiryFormat;
        }

        var month = int.Parse(match.Groups["month"].Value, CultureInfo.InvariantCulture);
        var year = 2000 + int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture);
        var expiryMonths = (year * 12) + month;
        var currentMonths = (now.Year * 12) + now.Month;

        if (expiryMonths < currentMonths)
        {
            return CardFieldError.ExpiryPast;
        }

        return expiryMonths > currentMonths + (MaxYearsAhead * 12) ? CardFieldError.ExpiryTooFar : null;
    }

    private static CardFieldError? CheckSecurityCode(string? value)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return CardFieldError.Required;
        }

        return SecurityCodePattern().IsMatch(text) ? null : CardFieldError.SecurityCodeInvalid;
    }

    private static CardFieldError? CheckCardHolder(string? value)
    {
        var name = WhitespacePattern().Replace(value ?? "", " ").Trim();
        if (name.Length == 0)
        {
            return CardFieldError.Required;
        }

        return name.Length is >= 2 and <= CardHolderMaxLength && CardHolderPattern().IsMatch(name)
            ? null
            : CardFieldError.CardHolderInvalid;
    }

    private static void Add(Dictionary<CardField, CardFieldError> errors, CardField field, CardFieldError? error)
    {
        if (error is { } value)
        {
            errors[field] = value;
        }
    }

    [GeneratedRegex(@"^[0-9]{12,19}\z")]
    private static partial Regex CardNumberPattern();

    [GeneratedRegex(@"^(?<month>0[1-9]|1[0-2])/(?<year>[0-9]{2})\z")]
    private static partial Regex ExpiryPattern();

    [GeneratedRegex(@"^[0-9]{3}\z")]
    private static partial Regex SecurityCodePattern();

    [GeneratedRegex(@"^\p{L}[\p{L} .'-]*\z")]
    private static partial Regex CardHolderPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}

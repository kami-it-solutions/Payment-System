using Bank.PaymentPage.CardPayment;

namespace Bank.PaymentPage.UnitTests;

public sealed class CardFormValidatorTests
{
    private static readonly CardFormValidator _validator = new(new FixedTimeProvider(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero)));

    private static CardFormInput ValidInput() => new()
    {
        CardNumber = "4538 1700 0000 0012",
        Expiry = "12/28",
        SecurityCode = "123",
        CardHolder = "MARKO PETROVIC",
    };

    [Fact]
    public void ValidInputHasNoErrors()
    {
        Assert.Empty(_validator.Validate(ValidInput()));
    }

    [Fact]
    public void EmptyInputReportsEveryFieldAsRequired()
    {
        var errors = _validator.Validate(new CardFormInput());

        Assert.Equal(4, errors.Count);
        Assert.All(errors.Values, error => Assert.Equal(CardFieldError.Required, error));
    }

    [Theory]
    [InlineData("4538170000000012")]
    [InlineData("5384 1700 0000 0014")]
    [InlineData("9891380000000017")]
    public void SeedCardNumbersPass(string cardNumber)
    {
        var input = ValidInput();
        input.CardNumber = cardNumber;

        Assert.False(_validator.Validate(input).ContainsKey(CardField.CardNumber));
    }

    [Theory]
    [InlineData("4538170000000013")]
    [InlineData("45381700000")]
    [InlineData("45381700000000120000")]
    [InlineData("4538-1700-0000-0012")]
    public void WrongCardNumbersFail(string cardNumber)
    {
        var input = ValidInput();
        input.CardNumber = cardNumber;

        Assert.Equal(CardFieldError.CardNumberInvalid, _validator.Validate(input)[CardField.CardNumber]);
    }

    [Theory]
    [InlineData("12/26", null)]
    [InlineData("11/26", nameof(CardFieldError.ExpiryPast))]
    [InlineData("12/46", null)]
    [InlineData("01/47", nameof(CardFieldError.ExpiryTooFar))]
    [InlineData("1228", nameof(CardFieldError.ExpiryFormat))]
    [InlineData("13/28", nameof(CardFieldError.ExpiryFormat))]
    [InlineData("00/28", nameof(CardFieldError.ExpiryFormat))]
    public void ExpiryIsCheckedAgainstTheCurrentMonth(string expiry, string? expected)
    {
        var input = ValidInput();
        input.Expiry = expiry;

        Assert.Equal(expected, ErrorFor(input, CardField.Expiry)?.ToString());
    }

    [Theory]
    [InlineData("12")]
    [InlineData("1234")]
    [InlineData("12a")]
    public void SecurityCodeMustHaveThreeDigits(string securityCode)
    {
        var input = ValidInput();
        input.SecurityCode = securityCode;

        Assert.Equal(CardFieldError.SecurityCodeInvalid, _validator.Validate(input)[CardField.SecurityCode]);
    }

    [Theory]
    [InlineData("Ana Petrović", null)]
    [InlineData("JEAN-LUC O'NEIL JR.", null)]
    [InlineData("A", nameof(CardFieldError.CardHolderInvalid))]
    [InlineData("ANA 2", nameof(CardFieldError.CardHolderInvalid))]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZA", nameof(CardFieldError.CardHolderInvalid))]
    public void CardHolderAllowsLettersAndNamePunctuation(string cardHolder, string? expected)
    {
        var input = ValidInput();
        input.CardHolder = cardHolder;

        Assert.Equal(expected, ErrorFor(input, CardField.CardHolder)?.ToString());
    }

    private static CardFieldError? ErrorFor(CardFormInput input, CardField field) =>
        _validator.Validate(input).TryGetValue(field, out var error) ? error : null;

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

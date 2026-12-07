using System.Globalization;
using Bank.PaymentPage.BankApi;

namespace Bank.PaymentPage.CardPayment;

internal sealed class CardFormInput
{
    public string? CardNumber { get; set; }
    public string? Expiry { get; set; }
    public string? SecurityCode { get; set; }
    public string? CardHolder { get; set; }

    public CardPaymentRequest ToPaymentRequest()
    {
        var expiry = Expiry!.Trim();

        return new CardPaymentRequest(
            CardNumber!.Replace(" ", "", StringComparison.Ordinal),
            int.Parse(expiry[..2], CultureInfo.InvariantCulture),
            2000 + int.Parse(expiry[3..], CultureInfo.InvariantCulture),
            SecurityCode!.Trim());
    }
}

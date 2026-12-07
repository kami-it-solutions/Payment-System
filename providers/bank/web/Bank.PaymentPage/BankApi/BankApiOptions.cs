namespace Bank.PaymentPage.BankApi;

internal sealed class BankApiOptions
{
    public const string SectionName = "BankApi";
    public const int MinimumServiceKeyLength = 64;

    public Uri? BaseAddress { get; set; }
    public string ServiceKey { get; set; } = "";
}

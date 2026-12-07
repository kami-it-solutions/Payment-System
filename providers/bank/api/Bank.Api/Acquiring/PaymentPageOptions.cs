namespace Bank.Api.Acquiring;

public sealed class PaymentPageOptions
{
    public const string SectionName = "PaymentPage";
    public const int MinimumServiceKeyLength = 64;

    public Uri? BaseUrl { get; set; }
    public string ServiceKey { get; set; } = "";
}

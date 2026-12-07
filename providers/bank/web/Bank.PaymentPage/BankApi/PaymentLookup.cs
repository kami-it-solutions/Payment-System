namespace Bank.PaymentPage.BankApi;

internal enum PaymentLookupOutcome
{
    Found,
    NotFound,
    Unavailable,
}

internal sealed record PaymentLookup(PaymentLookupOutcome Outcome, PaymentDetails? Payment)
{
    public static readonly PaymentLookup NotFound = new(PaymentLookupOutcome.NotFound, null);
    public static readonly PaymentLookup Unavailable = new(PaymentLookupOutcome.Unavailable, null);

    public static PaymentLookup Found(PaymentDetails payment) => new(PaymentLookupOutcome.Found, payment);
}

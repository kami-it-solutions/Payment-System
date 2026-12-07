using System.Text.Json.Serialization;

namespace Bank.PaymentPage.BankApi;

internal enum CardPaymentOutcome
{
    Completed,
    Expired,
    NotFound,
    Unavailable,
}

[JsonConverter(typeof(JsonStringEnumConverter<CardPaymentStatus>))]
internal enum CardPaymentStatus
{
    Approved,
    Declined,
    Error,
}

internal sealed record CardPaymentResult(CardPaymentStatus Status, string? ResultCode);

internal sealed record CardPayment(CardPaymentOutcome Outcome, CardPaymentResult? Result)
{
    public static readonly CardPayment Expired = new(CardPaymentOutcome.Expired, null);
    public static readonly CardPayment NotFound = new(CardPaymentOutcome.NotFound, null);
    public static readonly CardPayment Unavailable = new(CardPaymentOutcome.Unavailable, null);

    public static CardPayment Completed(CardPaymentResult result) => new(CardPaymentOutcome.Completed, result);
}

namespace Bank.Domain.Acquiring;

public static class PaymentResultCode
{
    public const string InvalidCardData = "INVALID_CARD_DATA";
    public const string CardBlocked = "CARD_BLOCKED";
    public const string InsufficientFunds = "INSUFFICIENT_FUNDS";
    public const string CurrencyNotSupported = "CURRENCY_NOT_SUPPORTED";
}

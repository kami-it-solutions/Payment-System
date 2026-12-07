namespace Bank.PaymentPage.CardPayment;

internal enum CardField
{
    CardNumber,
    Expiry,
    SecurityCode,
    CardHolder,
}

internal enum CardFieldError
{
    Required,
    CardNumberInvalid,
    ExpiryFormat,
    ExpiryPast,
    ExpiryTooFar,
    SecurityCodeInvalid,
    CardHolderInvalid,
}

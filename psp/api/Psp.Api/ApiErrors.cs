namespace Psp.Api;

internal static class ApiErrors
{
    public const string Unauthenticated = "UNAUTHENTICATED";
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string IdempotencyConflict = "IDEMPOTENCY_CONFLICT";
    public const string TimestampOutOfWindow = "TIMESTAMP_OUT_OF_WINDOW";
    public const string TransactionNotFound = "TRANSACTION_NOT_FOUND";
    public const string TransactionExpired = "TRANSACTION_EXPIRED";
    public const string TransactionAlreadyUsed = "TRANSACTION_ALREADY_USED";
    public const string PaymentAlreadyStarted = "PAYMENT_ALREADY_STARTED";
    public const string PaymentMethodNotAvailable = "PAYMENT_METHOD_NOT_AVAILABLE";
    public const string ProviderUnavailable = "PROVIDER_UNAVAILABLE";
    public const string ProviderError = "PROVIDER_ERROR";
    public const string PaymentNotFound = "PAYMENT_NOT_FOUND";
    public const string ResultConflict = "RESULT_CONFLICT";

    public const string Required = "REQUIRED";
    public const string TooLong = "TOO_LONG";
    public const string InvalidFormat = "INVALID_FORMAT";
    public const string UnsupportedCurrency = "UNSUPPORTED_CURRENCY";
    public const string NotPositive = "NOT_POSITIVE";

    public static IResult Problem(int statusCode, string code) =>
        TypedResults.Problem(statusCode: statusCode, extensions: new Dictionary<string, object?> { ["code"] = code });

    public static IResult Validation(Dictionary<string, string[]> errors) =>
        TypedResults.ValidationProblem(errors, extensions: new Dictionary<string, object?> { ["code"] = ValidationFailed });
}

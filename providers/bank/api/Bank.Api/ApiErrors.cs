namespace Bank.Api;

internal static class ApiErrors
{
    public const string Unauthenticated = "UNAUTHENTICATED";
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string UnknownMerchant = "UNKNOWN_MERCHANT";
    public const string IdempotencyConflict = "IDEMPOTENCY_CONFLICT";
    public const string PaymentRequestNotFound = "PAYMENT_REQUEST_NOT_FOUND";
    public const string PaymentRequestExpired = "PAYMENT_REQUEST_EXPIRED";

    public const string Required = "REQUIRED";
    public const string TooLong = "TOO_LONG";
    public const string InvalidFormat = "INVALID_FORMAT";
    public const string UnsupportedCurrency = "UNSUPPORTED_CURRENCY";
    public const string NotPositive = "NOT_POSITIVE";
    public const string OutOfRange = "OUT_OF_RANGE";

    public static IResult Problem(int statusCode, string code) =>
        TypedResults.Problem(statusCode: statusCode, extensions: new Dictionary<string, object?> { ["code"] = code });

    public static IResult Validation(Dictionary<string, string[]> errors) =>
        TypedResults.ValidationProblem(errors, extensions: new Dictionary<string, object?> { ["code"] = ValidationFailed });
}

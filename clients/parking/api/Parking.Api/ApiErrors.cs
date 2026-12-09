namespace Parking.Api;

internal static class ApiErrors
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string ZoneNotFound = "ZONE_NOT_FOUND";
    public const string VehicleNotFound = "VEHICLE_NOT_FOUND";
    public const string OutsidePaidHours = "OUTSIDE_PAID_HOURS";
    public const string DurationNotAllowed = "DURATION_NOT_ALLOWED";
    public const string PriceChanged = "PRICE_CHANGED";
    public const string IdempotencyConflict = "IDEMPOTENCY_CONFLICT";
    public const string PaymentProviderUnavailable = "PAYMENT_PROVIDER_UNAVAILABLE";
    public const string PaymentProviderError = "PAYMENT_PROVIDER_ERROR";

    public const string Required = "REQUIRED";
    public const string InvalidFormat = "INVALID_FORMAT";
    public const string UnsupportedCurrency = "UNSUPPORTED_CURRENCY";

    public static IResult Problem(int statusCode, string code, Dictionary<string, object?>? details = null)
    {
        var extensions = new Dictionary<string, object?>(details ?? []) { ["code"] = code };
        return TypedResults.Problem(statusCode: statusCode, extensions: extensions);
    }

    public static IResult Validation(Dictionary<string, string[]> errors) =>
        TypedResults.ValidationProblem(errors, extensions: new Dictionary<string, object?> { ["code"] = ValidationFailed });
}

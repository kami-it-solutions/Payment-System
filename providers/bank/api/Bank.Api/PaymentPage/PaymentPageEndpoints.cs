using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Bank.Application.Acquiring.GetPaymentPage;
using Bank.Application.Acquiring.PayWithCard;
using Bank.Application.Issuing;
using Bank.Domain.Acquiring;
using Microsoft.AspNetCore.WebUtilities;

namespace Bank.Api.PaymentPage;

internal static partial class PaymentPageEndpoints
{
    private const int MinExpiryYear = 2000;
    private const int MaxExpiryYear = 2099;

    public static IEndpointRouteBuilder MapPaymentPageEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/payment-requests/{paymentId:guid}", GetAsync);
        app.MapPost("/payment-requests/{paymentId:guid}/card-payment", PayAsync);

        return app;
    }

    private static async Task<IResult> GetAsync(Guid paymentId, GetPaymentPageHandler handler, CancellationToken cancellationToken)
    {
        var details = await handler.HandleAsync(paymentId, cancellationToken);
        if (details is null)
        {
            return ApiErrors.Problem(StatusCodes.Status404NotFound, ApiErrors.PaymentRequestNotFound);
        }

        var returnUrl = QueryHelpers.AddQueryString(
            details.PspReturnUrl, "paymentId", paymentId.ToString("D", CultureInfo.InvariantCulture));

        return TypedResults.Ok(new PaymentPageResponse(
            details.MerchantDisplayName,
            details.PspName,
            details.Amount.FormatAmount(),
            details.Amount.Currency,
            details.State.ToString(),
            details.ExpiresAt,
            new Uri(returnUrl)));
    }

    private static async Task<IResult> PayAsync(
        Guid paymentId,
        CardPaymentBody body,
        PayWithCardHandler handler,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var errors = Validate(body);
        if (errors.Count > 0)
        {
            return ApiErrors.Validation(errors);
        }

        var card = new CardDetails(body.Pan!, body.ExpiryMonth!.Value, body.ExpiryYear!.Value, body.SecurityCode!);
        var result = await handler.HandleAsync(paymentId, card, cancellationToken);
        var logger = loggerFactory.CreateLogger(typeof(PaymentPageEndpoints));

        switch (result.Outcome)
        {
            case PayWithCardOutcome.Completed:
                LogCompleted(logger, paymentId, result.Status!.Value, result.ResultCode, result.CardId);
                return TypedResults.Ok(new CardPaymentResponse(result.Status.Value.ToString(), result.ResultCode));
            case PayWithCardOutcome.Expired:
                LogExpired(logger, paymentId);
                return ApiErrors.Problem(StatusCodes.Status409Conflict, ApiErrors.PaymentRequestExpired);
            case PayWithCardOutcome.NotFound:
                return ApiErrors.Problem(StatusCodes.Status404NotFound, ApiErrors.PaymentRequestNotFound);
            default:
                throw new UnreachableException();
        }
    }

    private static Dictionary<string, string[]> Validate(CardPaymentBody body)
    {
        var errors = new Dictionary<string, string[]>();

        CheckPattern(errors, "pan", body.Pan, PanPattern());
        CheckPattern(errors, "securityCode", body.SecurityCode, SecurityCodePattern());
        CheckRange(errors, "expiryMonth", body.ExpiryMonth, 1, 12);
        CheckRange(errors, "expiryYear", body.ExpiryYear, MinExpiryYear, MaxExpiryYear);

        return errors;
    }

    private static void CheckPattern(Dictionary<string, string[]> errors, string field, string? value, Regex pattern)
    {
        if (string.IsNullOrEmpty(value))
        {
            errors[field] = [ApiErrors.Required];
        }
        else if (!pattern.IsMatch(value))
        {
            errors[field] = [ApiErrors.InvalidFormat];
        }
    }

    private static void CheckRange(Dictionary<string, string[]> errors, string field, int? value, int min, int max)
    {
        if (value is null)
        {
            errors[field] = [ApiErrors.Required];
        }
        else if (value < min || value > max)
        {
            errors[field] = [ApiErrors.OutOfRange];
        }
    }

    [GeneratedRegex(@"^[0-9]{12,19}\z")]
    private static partial Regex PanPattern();

    [GeneratedRegex(@"^[0-9]{3}\z")]
    private static partial Regex SecurityCodePattern();

    [LoggerMessage(Level = LogLevel.Information, Message = "Card payment {PaymentId} is {Status} with result {ResultCode}, card {CardId}.")]
    private static partial void LogCompleted(ILogger logger, Guid paymentId, PaymentRequestStatus status, string? resultCode, Guid? cardId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Card payment {PaymentId} was submitted after the form expired.")]
    private static partial void LogExpired(ILogger logger, Guid paymentId);
}

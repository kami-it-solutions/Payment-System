using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Psp.Api.Checkout;
using Psp.Application.Payments.CompletePayment;
using Psp.Domain.Common;
using Psp.PaymentMethods.Card.Bank;

namespace Psp.Api.Bank;

internal static partial class BankEndpoints
{
    private const int MerchantIdMaxLength = 32;
    private const int ResultCodeMaxLength = 32;

    public static IEndpointRouteBuilder MapBankCallbackEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/payment-results", ApplyResultAsync);

        return app;
    }

    public static IEndpointRouteBuilder MapBankReturnEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/return", ReturnAsync);

        return app;
    }

    private static async Task<IResult> ApplyResultAsync(
        BankPaymentResultBody body,
        BankPaymentResultHandler handler,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var errors = Validate(body, out var status, out var amount);
        if (errors.Count > 0)
        {
            return ApiErrors.Validation(errors);
        }

        var result = new BankPaymentResult(
            body.MerchantId!,
            body.Stan!,
            body.PspTimestamp!.Value,
            body.PaymentId!.Value,
            status,
            body.ResultCode,
            amount!,
            body.GlobalTransactionId!.Value,
            body.AcquirerTimestamp!.Value);
        var outcome = await handler.HandleAsync(result, cancellationToken);
        var logger = loggerFactory.CreateLogger(typeof(BankEndpoints));

        switch (outcome)
        {
            case CompletePaymentOutcome.Applied:
                LogApplied(logger, result.PaymentId, result.Status, result.ResultCode);
                return TypedResults.Ok();
            case CompletePaymentOutcome.AlreadyApplied:
                return TypedResults.Ok();
            case CompletePaymentOutcome.Conflict:
                LogConflict(logger, result.PaymentId, result.Status);
                return ApiErrors.Problem(StatusCodes.Status409Conflict, ApiErrors.ResultConflict);
            case CompletePaymentOutcome.NotFound:
                LogUnknownPayment(logger, result.PaymentId, result.Stan);
                return ApiErrors.Problem(StatusCodes.Status404NotFound, ApiErrors.PaymentNotFound);
            default:
                throw new UnreachableException();
        }
    }

    private static async Task<IResult> ReturnAsync(
        Guid? paymentId,
        BankReturnHandler handler,
        IOptions<CheckoutOptions> checkout,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        response.Headers.CacheControl = "no-store";
        response.Headers["Referrer-Policy"] = "no-referrer";

        var merchantReturn = paymentId is { } id ? await handler.HandleAsync(id, cancellationToken) : null;
        if (merchantReturn is null)
        {
            return TypedResults.Redirect(new Uri(checkout.Value.BaseUrl!, "/").ToString());
        }

        var url = QueryHelpers.AddQueryString(
            merchantReturn.Url,
            new Dictionary<string, string?>
            {
                ["merchantOrderId"] = merchantReturn.MerchantOrderId,
                ["status"] = merchantReturn.Status.ToString(),
            });
        return TypedResults.Redirect(url);
    }

    private static Dictionary<string, string[]> Validate(
        BankPaymentResultBody body, out BankPaymentStatus status, out Money? amount)
    {
        var errors = new Dictionary<string, string[]>();
        status = default;
        amount = null;

        if (string.IsNullOrEmpty(body.MerchantId))
        {
            errors["merchantId"] = [ApiErrors.Required];
        }
        else if (body.MerchantId.Length > MerchantIdMaxLength)
        {
            errors["merchantId"] = [ApiErrors.TooLong];
        }

        if (string.IsNullOrEmpty(body.Stan))
        {
            errors["stan"] = [ApiErrors.Required];
        }
        else if (!StanPattern().IsMatch(body.Stan))
        {
            errors["stan"] = [ApiErrors.InvalidFormat];
        }

        if (string.IsNullOrEmpty(body.Status))
        {
            errors["status"] = [ApiErrors.Required];
        }
        else if (!TryParseStatus(body.Status, out status))
        {
            errors["status"] = [ApiErrors.InvalidFormat];
        }

        if (body.ResultCode?.Length > ResultCodeMaxLength)
        {
            errors["resultCode"] = [ApiErrors.TooLong];
        }

        if (string.IsNullOrEmpty(body.Currency))
        {
            errors["currency"] = [ApiErrors.Required];
        }
        else if (!Money.IsSupportedCurrency(body.Currency))
        {
            errors["currency"] = [ApiErrors.UnsupportedCurrency];
        }

        if (string.IsNullOrEmpty(body.Amount))
        {
            errors["amount"] = [ApiErrors.Required];
        }
        else if (!errors.ContainsKey("currency") && !Money.TryParse(body.Amount, body.Currency!, out amount))
        {
            errors["amount"] = [ApiErrors.InvalidFormat];
        }

        Require(errors, "pspTimestamp", body.PspTimestamp);
        Require(errors, "paymentId", body.PaymentId);
        Require(errors, "globalTransactionId", body.GlobalTransactionId);
        Require(errors, "acquirerTimestamp", body.AcquirerTimestamp);

        return errors;
    }

    private static bool TryParseStatus(string text, out BankPaymentStatus status)
    {
        BankPaymentStatus? parsed = text switch
        {
            nameof(BankPaymentStatus.Approved) => BankPaymentStatus.Approved,
            nameof(BankPaymentStatus.Declined) => BankPaymentStatus.Declined,
            nameof(BankPaymentStatus.Error) => BankPaymentStatus.Error,
            _ => null,
        };
        status = parsed.GetValueOrDefault();
        return parsed is not null;
    }

    private static void Require<T>(Dictionary<string, string[]> errors, string field, T? value)
        where T : struct
    {
        if (value is null)
        {
            errors[field] = [ApiErrors.Required];
        }
    }

    [GeneratedRegex("^[0-9]{6}\\z")]
    private static partial Regex StanPattern();

    [LoggerMessage(Level = LogLevel.Information, Message = "Bank result for payment {PaymentId} applied: {Status}, code {ResultCode}.")]
    private static partial void LogApplied(ILogger logger, Guid paymentId, BankPaymentStatus status, string? resultCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bank result {Status} for payment {PaymentId} conflicts with the stored result.")]
    private static partial void LogConflict(ILogger logger, Guid paymentId, BankPaymentStatus status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bank result for unknown payment {PaymentId} with STAN {Stan}.")]
    private static partial void LogUnknownPayment(ILogger logger, Guid paymentId, string stan);
}

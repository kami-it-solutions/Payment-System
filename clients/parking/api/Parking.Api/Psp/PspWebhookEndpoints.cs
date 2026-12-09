using System.Diagnostics;
using Parking.Application.Payments.ApplyPaymentResult;
using Parking.Domain.Common;

namespace Parking.Api.Psp;

// Answers 200 also when a paid order is turned to a refund, so the PSP retries only what may still succeed.
internal static partial class PspWebhookEndpoints
{
    private const int MerchantOrderIdMaxLength = 64;
    private const int ResultCodeMaxLength = 32;
    private const int GlobalTransactionIdMaxLength = 64;

    public static IEndpointRouteBuilder MapPspWebhookEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/payment-results", ApplyResultAsync);

        return app;
    }

    private static async Task<IResult> ApplyResultAsync(
        PspPaymentResultBody body,
        ApplyPaymentResultHandler handler,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var errors = Validate(body, out var status, out var amount);
        if (errors.Count > 0)
        {
            return ApiErrors.Validation(errors);
        }

        var command = new ApplyPaymentResultCommand(
            body.MerchantOrderId!, status, body.ResultCode, amount!, body.GlobalTransactionId, body.PaidAt);
        var outcome = await handler.HandleAsync(command, cancellationToken);
        var logger = loggerFactory.CreateLogger(typeof(PspWebhookEndpoints));

        switch (outcome)
        {
            case ApplyPaymentResultOutcome.Applied:
            case ApplyPaymentResultOutcome.AlreadyApplied:
                return TypedResults.Ok();
            case ApplyPaymentResultOutcome.Conflict:
                LogConflict(logger, body.EventId, command.MerchantOrderId, status);
                return ApiErrors.Problem(StatusCodes.Status409Conflict, ApiErrors.ResultConflict);
            case ApplyPaymentResultOutcome.OrderNotFound:
                LogUnknownOrder(logger, body.EventId, command.MerchantOrderId);
                return ApiErrors.Problem(StatusCodes.Status404NotFound, ApiErrors.OrderNotFound);
            default:
                throw new UnreachableException();
        }
    }

    private static Dictionary<string, string[]> Validate(
        PspPaymentResultBody body, out PspPaymentStatus status, out Money? amount)
    {
        var errors = new Dictionary<string, string[]>();
        status = default;
        amount = null;

        if (string.IsNullOrEmpty(body.MerchantOrderId))
        {
            errors["merchantOrderId"] = [ApiErrors.Required];
        }
        else if (body.MerchantOrderId.Length > MerchantOrderIdMaxLength)
        {
            errors["merchantOrderId"] = [ApiErrors.TooLong];
        }

        if (string.IsNullOrEmpty(body.Status))
        {
            errors["status"] = [ApiErrors.Required];
        }
        else if (!Enum.TryParse(body.Status, ignoreCase: false, out status) || !Enum.IsDefined(status))
        {
            errors["status"] = [ApiErrors.InvalidFormat];
        }

        if (body.ResultCode?.Length > ResultCodeMaxLength)
        {
            errors["resultCode"] = [ApiErrors.TooLong];
        }

        if (body.GlobalTransactionId?.Length > GlobalTransactionIdMaxLength)
        {
            errors["globalTransactionId"] = [ApiErrors.TooLong];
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

        if (status == PspPaymentStatus.Succeeded && body.PaidAt is null)
        {
            errors["paidAt"] = [ApiErrors.Required];
        }

        return errors;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "PSP webhook {EventId} for order {MerchantOrderId} with status {Status} conflicts with the stored result.")]
    private static partial void LogConflict(ILogger logger, Guid? eventId, string merchantOrderId, PspPaymentStatus status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "PSP webhook {EventId} names unknown order {MerchantOrderId}.")]
    private static partial void LogUnknownOrder(ILogger logger, Guid? eventId, string merchantOrderId);
}

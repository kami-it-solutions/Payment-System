using System.Diagnostics;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Psp.Api.Authentication;
using Psp.Api.Checkout;
using Psp.Application.Transactions.InitiateTransaction;
using Psp.Domain.Common;

namespace Psp.Api.Transactions;

internal static partial class TransactionEndpoints
{
    private const int MerchantOrderIdMaxLength = 64;

    public static IEndpointRouteBuilder MapTransactionEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/transactions", InitiateAsync);

        return app;
    }

    private static async Task<IResult> InitiateAsync(
        InitiateTransactionBody body,
        ClaimsPrincipal user,
        InitiateTransactionHandler handler,
        IOptions<CheckoutOptions> checkout,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var errors = Validate(body, out var amount);
        if (errors.Count > 0)
        {
            return ApiErrors.Validation(errors);
        }

        var command = new InitiateTransactionCommand(
            user.GetMerchantId(), body.MerchantOrderId!, body.MerchantTimestamp!.Value, amount!);
        var result = await handler.HandleAsync(command, cancellationToken);

        switch (result.Outcome)
        {
            case InitiateTransactionOutcome.Created:
                var logger = loggerFactory.CreateLogger(typeof(TransactionEndpoints));
                LogInitiated(logger, result.TransactionId, command.MerchantId);
                return TypedResults.Created((string?)null, ToResponse(result, checkout.Value));
            case InitiateTransactionOutcome.AlreadyExists:
                return TypedResults.Ok(ToResponse(result, checkout.Value));
            case InitiateTransactionOutcome.TimestampOutOfWindow:
                return ApiErrors.Problem(StatusCodes.Status422UnprocessableEntity, ApiErrors.TimestampOutOfWindow);
            case InitiateTransactionOutcome.IdempotencyConflict:
                return ApiErrors.Problem(StatusCodes.Status409Conflict, ApiErrors.IdempotencyConflict);
            default:
                throw new UnreachableException();
        }
    }

    private static InitiateTransactionResponse ToResponse(InitiateTransactionResult result, CheckoutOptions options) =>
        new(result.TransactionId, new Uri(options.BaseUrl!, $"/pay/{result.TransactionId}"), result.ExpiresAt);

    private static Dictionary<string, string[]> Validate(InitiateTransactionBody body, out Money? amount)
    {
        var errors = new Dictionary<string, string[]>();
        amount = null;

        if (string.IsNullOrEmpty(body.MerchantOrderId))
        {
            errors["merchantOrderId"] = [ApiErrors.Required];
        }
        else if (body.MerchantOrderId.Length > MerchantOrderIdMaxLength)
        {
            errors["merchantOrderId"] = [ApiErrors.TooLong];
        }
        else if (!MerchantOrderIdPattern().IsMatch(body.MerchantOrderId))
        {
            errors["merchantOrderId"] = [ApiErrors.InvalidFormat];
        }

        if (body.MerchantTimestamp is null)
        {
            errors["merchantTimestamp"] = [ApiErrors.Required];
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
        else if (!errors.ContainsKey("currency"))
        {
            if (!Money.TryParse(body.Amount, body.Currency!, out amount))
            {
                errors["amount"] = [ApiErrors.InvalidFormat];
            }
            else if (amount.Amount <= 0)
            {
                errors["amount"] = [ApiErrors.NotPositive];
            }
        }

        return errors;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_-]+\z")]
    private static partial Regex MerchantOrderIdPattern();

    [LoggerMessage(Level = LogLevel.Information, Message = "Transaction {TransactionId} initiated for merchant {MerchantId}.")]
    private static partial void LogInitiated(ILogger logger, Guid transactionId, Guid merchantId);
}

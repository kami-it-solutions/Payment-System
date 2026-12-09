using System.Diagnostics;
using Microsoft.Extensions.Options;
using Psp.Application.Checkout.GetCheckout;
using Psp.Application.Payments.ReturnToMerchant;
using Psp.Application.Payments.StartPayment;
using Psp.Application.Transactions.ExpireTransaction;

namespace Psp.Api.Checkout;

internal static class CheckoutEndpoints
{
    private const int MethodMaxLength = 32;

    public static IEndpointRouteBuilder MapCheckoutEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/transactions/{transactionId:guid}", GetAsync);
        app.MapPost("/transactions/{transactionId:guid}/payments", StartPaymentAsync);
        app.MapGet("/transactions/{transactionId:guid}/return", ReturnAsync);

        return app;
    }

    private static async Task<IResult> GetAsync(
        Guid transactionId, GetCheckoutHandler handler, HttpResponse response, CancellationToken cancellationToken)
    {
        response.Headers.CacheControl = "no-store";

        var details = await handler.HandleAsync(transactionId, cancellationToken);
        if (details is null)
        {
            return ApiErrors.Problem(StatusCodes.Status404NotFound, ApiErrors.TransactionNotFound);
        }

        return TypedResults.Ok(new CheckoutResponse(
            details.MerchantDisplayName,
            details.Amount.FormatAmount(),
            details.Amount.Currency,
            details.State.ToString(),
            details.ExpiresAt,
            details.PaymentMethods));
    }

    private static async Task<IResult> StartPaymentAsync(
        Guid transactionId,
        StartPaymentBody body,
        StartPaymentHandler handler,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        response.Headers.CacheControl = "no-store";

        if (string.IsNullOrEmpty(body.Method))
        {
            return ApiErrors.Validation(new Dictionary<string, string[]> { ["method"] = [ApiErrors.Required] });
        }

        if (body.Method.Length > MethodMaxLength)
        {
            return ApiErrors.Validation(new Dictionary<string, string[]> { ["method"] = [ApiErrors.TooLong] });
        }

        var result = await handler.HandleAsync(new StartPaymentCommand(transactionId, body.Method), cancellationToken);

        return result.Outcome switch
        {
            StartPaymentOutcome.Redirect => TypedResults.Ok(new StartPaymentResponse(result.RedirectUrl!)),
            StartPaymentOutcome.TransactionNotFound =>
                ApiErrors.Problem(StatusCodes.Status404NotFound, ApiErrors.TransactionNotFound),
            StartPaymentOutcome.TransactionExpired =>
                ApiErrors.Problem(StatusCodes.Status409Conflict, ApiErrors.TransactionExpired),
            StartPaymentOutcome.TransactionAlreadyUsed =>
                ApiErrors.Problem(StatusCodes.Status409Conflict, ApiErrors.TransactionAlreadyUsed),
            StartPaymentOutcome.PaymentAlreadyStarted =>
                ApiErrors.Problem(StatusCodes.Status409Conflict, ApiErrors.PaymentAlreadyStarted),
            StartPaymentOutcome.PaymentMethodNotAvailable =>
                ApiErrors.Problem(StatusCodes.Status422UnprocessableEntity, ApiErrors.PaymentMethodNotAvailable),
            StartPaymentOutcome.ProviderUnavailable =>
                ApiErrors.Problem(StatusCodes.Status503ServiceUnavailable, ApiErrors.ProviderUnavailable),
            StartPaymentOutcome.ProviderRejected =>
                ApiErrors.Problem(StatusCodes.Status502BadGateway, ApiErrors.ProviderError),
            _ => throw new UnreachableException(),
        };
    }

    // "Nazad na <merchant>" on an expired or used checkout.
    private static async Task<IResult> ReturnAsync(
        Guid transactionId,
        ExpireTransactionHandler expireTransaction,
        ReturnToMerchantHandler returnToMerchant,
        IOptions<CheckoutOptions> checkout,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        await expireTransaction.HandleAsync(transactionId, cancellationToken);
        var merchantReturn = await returnToMerchant.HandleAsync(transactionId, cancellationToken);
        return MerchantRedirect.To(merchantReturn, checkout.Value, response);
    }
}

using Psp.Application.Checkout.GetCheckout;

namespace Psp.Api.Checkout;

internal static class CheckoutEndpoints
{
    public static IEndpointRouteBuilder MapCheckoutEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/transactions/{transactionId:guid}", GetAsync);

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
}

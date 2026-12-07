using System.Globalization;
using Bank.Application.Acquiring.GetPaymentPage;
using Microsoft.AspNetCore.WebUtilities;

namespace Bank.Api.PaymentPage;

internal static class PaymentPageEndpoints
{
    public static IEndpointRouteBuilder MapPaymentPageEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/payment-requests/{paymentId:guid}", GetAsync);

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
}

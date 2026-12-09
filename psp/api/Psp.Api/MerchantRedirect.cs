using Microsoft.AspNetCore.WebUtilities;
using Psp.Api.Checkout;
using Psp.Application.Payments.ReturnToMerchant;

namespace Psp.Api;

internal static class MerchantRedirect
{
    public static IResult To(MerchantReturn? merchantReturn, CheckoutOptions checkout, HttpResponse response)
    {
        response.Headers.CacheControl = "no-store";
        response.Headers["Referrer-Policy"] = "no-referrer";

        if (merchantReturn is null)
        {
            return TypedResults.Redirect(new Uri(checkout.BaseUrl!, "/").ToString());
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
}

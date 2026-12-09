namespace Bank.PaymentPage;

internal static class SecurityHeaders
{
    private const string FormAction = "form-action 'self'";
    private const string ContentSecurityPolicy =
        "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; font-src 'self'; "
        + FormAction + "; frame-ancestors 'none'; base-uri 'self'";

    // Browsers apply form-action to the redirect that answers a post, so the PSP origin is allowed for that response only.
    public static void AllowFormRedirectTo(HttpResponse response, Uri target) =>
        response.Headers.ContentSecurityPolicy = ContentSecurityPolicy.Replace(
            FormAction, $"{FormAction} {target.GetLeftPart(UriPartial.Authority)}", StringComparison.Ordinal);

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            headers.CacheControl = "no-cache, no-store";
            headers.Pragma = "no-cache";
            headers["Referrer-Policy"] = "no-referrer";
            headers.XContentTypeOptions = "nosniff";

            await next(context);
        });
}

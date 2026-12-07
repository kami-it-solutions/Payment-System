using System.Security.Claims;
using System.Text.Encodings.Web;
using Bank.Api.Acquiring;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Bank.Api.Authentication;

internal sealed class PaymentPageKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<PaymentPageOptions> paymentPage)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const string CallerName = "bank-payment-page";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!ServiceKey.TryReadBearer(Request.Headers.Authorization, out var key))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (!ServiceKey.Matches(paymentPage.Value.ServiceKey, key))
        {
            return Task.FromResult(AuthenticateResult.Fail("Service key does not match."));
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, CallerName)], PaymentPageAuthentication.SchemeName);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), PaymentPageAuthentication.SchemeName)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        ApiErrors.Problem(StatusCodes.Status401Unauthorized, ApiErrors.Unauthenticated).ExecuteAsync(Context);
}

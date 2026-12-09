using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Parking.Infrastructure.Psp;

namespace Parking.Api.Authentication;

internal sealed class PspWebhookAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<PspWebhookOptions> webhook)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const int MaxBodyLength = 16 * 1024;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(PspWebhookSignature.SignatureInputHeader, out var signatureInput))
        {
            return AuthenticateResult.NoResult();
        }

        if (Request.ContentLength > MaxBodyLength)
        {
            return AuthenticateResult.Fail("Body is too large.");
        }

        Request.EnableBuffering();
        using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, Context.RequestAborted);
        Request.Body.Position = 0;

        var request = new SignedRequest(
            Request.Method,
            Request.PathBase.Add(Request.Path).ToUriComponent(),
            Request.QueryString.HasValue ? Request.QueryString.ToUriComponent() : "?",
            buffer.ToArray(),
            Request.Headers[PspWebhookSignature.ContentDigestHeader],
            signatureInput,
            Request.Headers[PspWebhookSignature.SignatureHeader]);
        var check = PspWebhookSignature.Verify(
            request, TimeProvider.GetUtcNow(), webhook.Value.KeyId, Encoding.UTF8.GetBytes(webhook.Value.Secret));

        if (check != SignatureCheck.Valid)
        {
            return AuthenticateResult.Fail($"PSP webhook signature check failed: {check}.");
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, webhook.Value.KeyId)], PspWebhookAuthentication.SchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), PspWebhookAuthentication.SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        ApiErrors.Problem(StatusCodes.Status401Unauthorized, ApiErrors.Unauthenticated).ExecuteAsync(Context);
}

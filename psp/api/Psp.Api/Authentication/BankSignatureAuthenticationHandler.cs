using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Psp.PaymentMethods.Card;
using Psp.PaymentMethods.Card.Bank;

namespace Psp.Api.Authentication;

// Checks the Bank's callbacks with the same key and RFC 9421 profile the card plug-in signs its Bank requests with.
internal sealed class BankSignatureAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<CardOptions> card)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const int MaxBodyLength = 16 * 1024;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(BankRequestSignature.SignatureInputHeader, out var signatureInput))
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
            Request.Headers[BankRequestSignature.ContentDigestHeader],
            signatureInput,
            Request.Headers[BankRequestSignature.SignatureHeader]);
        var check = BankRequestSignature.Verify(
            request, TimeProvider.GetUtcNow(), card.Value.KeyId, Encoding.UTF8.GetBytes(card.Value.Secret));

        if (check != SignatureCheck.Valid)
        {
            return AuthenticateResult.Fail($"Bank signature check failed: {check}.");
        }

        var identity = new ClaimsIdentity([new Claim(BankAuthentication.KeyIdClaim, card.Value.KeyId)], BankAuthentication.SchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), BankAuthentication.SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        ApiErrors.Problem(StatusCodes.Status401Unauthorized, ApiErrors.Unauthenticated).ExecuteAsync(Context);
}

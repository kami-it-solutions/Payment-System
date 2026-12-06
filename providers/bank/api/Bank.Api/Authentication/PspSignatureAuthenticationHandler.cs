using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using Bank.Application;
using Bank.Application.Acquiring;
using Bank.Domain.Acquiring;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bank.Api.Authentication;

internal sealed class PspSignatureAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IBankDbContext db,
    IPspSecretProtector secretProtector)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private static readonly TimeSpan _createdWindow = TimeSpan.FromMinutes(5);

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(PspSignature.InputHeader, out var input))
        {
            return AuthenticateResult.NoResult();
        }

        if (!PspSignature.TryParseInput(input, out var created, out var keyId)
            || !PspSignature.TryParseSignature(Request.Headers[PspSignature.SignatureHeader], out var signature))
        {
            return AuthenticateResult.Fail("Signature headers do not match the profile.");
        }

        if ((TimeProvider.GetUtcNow() - DateTimeOffset.FromUnixTimeSeconds(created)).Duration() > _createdWindow)
        {
            return AuthenticateResult.Fail("Signature created outside the allowed window.");
        }

        Request.EnableBuffering();
        var bodyHash = await SHA256.HashDataAsync(Request.Body, Context.RequestAborted);
        Request.Body.Position = 0;

        var contentDigest = PspSignature.ContentDigest(bodyHash);
        if (!string.Equals(Request.Headers[PspSignature.ContentDigestHeader], contentDigest, StringComparison.Ordinal))
        {
            return AuthenticateResult.Fail("Content-Digest does not match the body.");
        }

        var credential = await db.Set<PspCredential>().AsNoTracking()
            .Where(c => c.KeyId == keyId && c.Status == PspCredentialStatus.Active)
            .Join(db.Set<Psp>().Where(p => p.Status == PspStatus.Active), c => c.PspId, p => p.Id, (c, _) => new { c.PspId, c.EncryptedSecret })
            .SingleOrDefaultAsync(Context.RequestAborted);

        if (credential is null)
        {
            return AuthenticateResult.Fail("Unknown or inactive key.");
        }

        var path = Request.PathBase.Add(Request.Path).ToUriComponent();
        var query = Request.QueryString.HasValue ? Request.QueryString.ToUriComponent() : "?";
        var signatureBase = PspSignature.SignatureBase(
            Request.Method, path, query, contentDigest, PspSignature.SignatureParams(created, keyId));
        var expected = PspSignature.Sign(secretProtector.Unprotect(keyId, credential.EncryptedSecret), signatureBase);

        if (!CryptographicOperations.FixedTimeEquals(expected, signature))
        {
            return AuthenticateResult.Fail("Signature does not match.");
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(PspAuthentication.PspIdClaim, credential.PspId.ToString("D", CultureInfo.InvariantCulture)),
                new Claim(PspAuthentication.KeyIdClaim, keyId),
            ],
            PspAuthentication.SchemeName);

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), PspAuthentication.SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        ApiErrors.Problem(StatusCodes.Status401Unauthorized, ApiErrors.Unauthenticated).ExecuteAsync(Context);
}

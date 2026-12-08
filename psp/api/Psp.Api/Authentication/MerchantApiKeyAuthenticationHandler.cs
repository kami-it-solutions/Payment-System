using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Psp.Application;
using Psp.Application.Merchants;
using Psp.Domain.Merchants;

namespace Psp.Api.Authentication;

internal sealed class MerchantApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IPspDbContext db,
    IApiKeyHasher apiKeyHasher)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? authorization = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(authorization))
        {
            return AuthenticateResult.NoResult();
        }

        if (!ApiKeyToken.TryParse(authorization, out var keyId, out var secret))
        {
            return AuthenticateResult.Fail("Authorization header is not an API key.");
        }

        var key = await db.Set<ApiKey>().AsNoTracking()
            .Where(k => k.KeyId == keyId && k.Status == ApiKeyStatus.Active)
            .Join(
                db.Set<Merchant>().Where(m => m.Status == MerchantStatus.Active),
                k => k.MerchantId,
                m => m.Id,
                (k, m) => new { k.MerchantId, k.SecretHash, m.ClientId })
            .Join(
                db.Set<Client>().Where(c => c.Status == ClientStatus.Active),
                x => x.ClientId,
                c => c.Id,
                (x, _) => new { x.MerchantId, x.SecretHash })
            .SingleOrDefaultAsync(Context.RequestAborted);

        if (key is null || !CryptographicOperations.FixedTimeEquals(apiKeyHasher.Hash(secret), key.SecretHash))
        {
            return AuthenticateResult.Fail("Unknown, inactive or wrong API key.");
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(MerchantAuthentication.MerchantIdClaim, key.MerchantId.ToString("D", CultureInfo.InvariantCulture)),
                new Claim(MerchantAuthentication.KeyIdClaim, keyId),
            ],
            MerchantAuthentication.SchemeName);

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), MerchantAuthentication.SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        ApiErrors.Problem(StatusCodes.Status401Unauthorized, ApiErrors.Unauthenticated).ExecuteAsync(Context);
}

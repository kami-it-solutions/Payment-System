using System.Text;
using Microsoft.Extensions.Options;

namespace Psp.PaymentMethods.Card.Bank;

// Runs inside the retry handler, so every attempt is signed with a fresh created time.
internal sealed class BankSignatureHandler(IOptions<CardOptions> options, TimeProvider timeProvider) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? [] : await request.Content.ReadAsByteArrayAsync(cancellationToken);
        var headers = BankRequestSignature.Create(
            request.Method.Method,
            request.RequestUri!,
            body,
            timeProvider.GetUtcNow().ToUnixTimeSeconds(),
            options.Value.KeyId,
            Encoding.UTF8.GetBytes(options.Value.Secret));

        Set(request, BankRequestSignature.ContentDigestHeader, headers.ContentDigest);
        Set(request, BankRequestSignature.SignatureInputHeader, headers.SignatureInput);
        Set(request, BankRequestSignature.SignatureHeader, headers.Signature);

        return await base.SendAsync(request, cancellationToken);
    }

    private static void Set(HttpRequestMessage request, string name, string value)
    {
        request.Headers.Remove(name);
        request.Headers.TryAddWithoutValidation(name, value);
    }
}

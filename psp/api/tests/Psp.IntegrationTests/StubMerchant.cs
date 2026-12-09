using System.Collections.Concurrent;
using System.Net;

namespace Psp.IntegrationTests;

// Receives webhooks like a merchant and answers with the status the test sets.
internal sealed class StubMerchant : HttpMessageHandler
{
    public HttpStatusCode Answer { get; set; } = HttpStatusCode.OK;
    public bool Unreachable { get; set; }

    public ConcurrentQueue<ReceivedWebhook> Received { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Unreachable)
        {
            throw new HttpRequestException("Connection refused.");
        }

        Received.Enqueue(new ReceivedWebhook(
            request.RequestUri!.AbsolutePath,
            await request.Content!.ReadAsByteArrayAsync(cancellationToken),
            request.Headers.GetValues("Content-Digest").Single(),
            request.Headers.GetValues("Signature-Input").Single(),
            request.Headers.GetValues("Signature").Single()));

        return new HttpResponseMessage(Answer);
    }
}

internal sealed record ReceivedWebhook(string Path, byte[] Body, string ContentDigest, string SignatureInput, string Signature);

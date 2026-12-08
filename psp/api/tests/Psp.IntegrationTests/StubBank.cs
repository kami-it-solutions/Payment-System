using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Psp.IntegrationTests;

// Answers like the Bank: the same STAN and PSP_TIMESTAMP get the same payment.
internal sealed class StubBank : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, Guid> _payments = new();
    private int _failuresLeft;

    public ConcurrentQueue<JsonElement> Requests { get; } = new();

    public void FailNext(int count) => _failuresLeft = count;

    public static Uri PaymentUrl(Guid paymentId) => new($"https://bank.test/pay/{paymentId}");

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
        Requests.Enqueue(body);

        if (Interlocked.Decrement(ref _failuresLeft) >= 0)
        {
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        }

        var key = $"{body.GetProperty("stan").GetString()}|{body.GetProperty("pspTimestamp").GetString()}";
        var paymentId = _payments.GetOrAdd(key, _ => Guid.NewGuid());

        return new HttpResponseMessage(HttpStatusCode.Created)
        {
            Content = JsonContent.Create(new { paymentId, paymentUrl = PaymentUrl(paymentId) }),
        };
    }
}

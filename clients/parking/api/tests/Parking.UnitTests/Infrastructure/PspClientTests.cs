using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Parking.Application.Payments;
using Parking.Domain.Common;
using Parking.Infrastructure.Psp;

namespace Parking.UnitTests.Infrastructure;

public sealed class PspClientTests
{
    private static readonly string _apiKey = "psp_parking-key-1_" + new string('a', 64);

    private static readonly PspTransactionRequest _request = new(
        "3f2b8c1e-7d4a-4e9b-a6c5-0d1e2f3a4b5c",
        new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.FromHours(1)),
        Money.Create(60m, "RSD"));

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task InitSendsTheKeyAndTheAmountAsADecimalString()
    {
        var transactionId = Guid.NewGuid();
        var psp = new StubHandler(_ => Initiated(transactionId));

        var result = await CreateClient(psp).InitiateTransactionAsync(_request, CancellationToken);

        Assert.Equal(PspTransactionOutcome.Initiated, result.Outcome);
        Assert.Equal(transactionId, result.TransactionId);
        Assert.Equal(new Uri($"https://checkout.test/pay/{transactionId}"), result.CheckoutUrl);
        var sent = Assert.Single(psp.Requests);
        Assert.Equal("/api/merchant/transactions", sent.Path);
        Assert.Equal($"Bearer {_apiKey}", sent.Authorization);
        Assert.Equal(
            """{"merchantOrderId":"3f2b8c1e-7d4a-4e9b-a6c5-0d1e2f3a4b5c","merchantTimestamp":"2026-12-09T10:00:00+01:00","amount":"60.00","currency":"RSD"}""",
            sent.Body);
    }

    [Fact]
    public async Task ServerErrorIsRetriedOnceThenUnavailable()
    {
        var psp = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        var result = await CreateClient(psp).InitiateTransactionAsync(_request, CancellationToken);

        Assert.Equal(PspTransactionOutcome.Unavailable, result.Outcome);
        Assert.Equal(2, psp.Requests.Count);
    }

    [Fact]
    public async Task ConnectionFailureIsUnavailable()
    {
        var psp = new StubHandler(_ => throw new HttpRequestException("Connection refused."));

        var result = await CreateClient(psp).InitiateTransactionAsync(_request, CancellationToken);

        Assert.Equal(PspTransactionOutcome.Unavailable, result.Outcome);
    }

    [Fact]
    public async Task RejectionIsNotRetried()
    {
        var psp = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Conflict)
        {
            Content = new StringContent("""{"status":409,"code":"IDEMPOTENCY_CONFLICT"}""", Encoding.UTF8, "application/problem+json"),
        });

        var result = await CreateClient(psp).InitiateTransactionAsync(_request, CancellationToken);

        Assert.Equal(PspTransactionOutcome.Rejected, result.Outcome);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal("IDEMPOTENCY_CONFLICT", result.ErrorCode);
        Assert.Single(psp.Requests);
    }

    private static HttpResponseMessage Initiated(Guid transactionId) =>
        new(HttpStatusCode.Created)
        {
            Content = JsonContent.Create(new
            {
                transactionId,
                checkoutUrl = $"https://checkout.test/pay/{transactionId}",
                expiresAt = "2026-12-09T09:15:00Z",
            }),
        };

    private static IPspClient CreateClient(StubHandler psp)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Psp:BaseAddress"] = "https://psp.test",
                ["Psp:ApiKey"] = _apiKey,
            })
            .Build();

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddPspClient();
        services.AddHttpClient<IPspClient, PspClient>().ConfigurePrimaryHttpMessageHandler(() => psp);

        return services.BuildServiceProvider().GetRequiredService<IPspClient>();
    }

    private sealed record SentRequest(string Path, string Body, string? Authorization);

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<SentRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new SentRequest(request.RequestUri!.AbsolutePath, body, request.Headers.Authorization?.ToString()));

            return respond(request);
        }
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Psp.PaymentMethods.Card;
using Psp.PaymentMethods.Card.Bank;
using Psp.UnitTests.Signing;

namespace Psp.UnitTests.Card;

public sealed class BankClientTests
{
    private static readonly BankPaymentRequest _request = new(
        "384000000000001",
        "60.00",
        "RSD",
        "000042",
        new DateTimeOffset(2026, 12, 8, 10, 15, 30, TimeSpan.Zero).AddTicks(1_234_560),
        "NS Parking System");

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RequestIsSignedAsTheGoldenVector()
    {
        var paymentId = Guid.NewGuid();
        var bank = new StubHandler(_ => Created(paymentId));

        var result = await CreateClient(bank).CreatePaymentRequestAsync(_request, CancellationToken);

        Assert.Equal(BankPaymentRequestOutcome.Created, result.Outcome);
        Assert.Equal(paymentId, result.PaymentId);
        var sent = Assert.Single(bank.Requests);
        Assert.Equal(GoldenVector.Body, sent.Body);
        Assert.Equal(GoldenVector.Path, sent.Path);
        Assert.Equal(GoldenVector.ContentDigest, sent.Headers["Content-Digest"]);
        Assert.Equal(GoldenVector.SignatureInput, sent.Headers["Signature-Input"]);
        Assert.Equal(GoldenVector.Signature, sent.Headers["Signature"]);
    }

    [Fact]
    public async Task ServerErrorIsRetriedOnceThenUnavailable()
    {
        var bank = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        var result = await CreateClient(bank).CreatePaymentRequestAsync(_request, CancellationToken);

        Assert.Equal(BankPaymentRequestOutcome.Unavailable, result.Outcome);
        Assert.Equal(2, bank.Requests.Count);
    }

    [Fact]
    public async Task ConnectionFailureIsUnavailable()
    {
        var bank = new StubHandler(_ => throw new HttpRequestException("Connection refused."));

        var result = await CreateClient(bank).CreatePaymentRequestAsync(_request, CancellationToken);

        Assert.Equal(BankPaymentRequestOutcome.Unavailable, result.Outcome);
    }

    [Fact]
    public async Task RejectionIsNotRetried()
    {
        var bank = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.UnprocessableEntity)
        {
            Content = new StringContent("""{"status":422,"code":"UNKNOWN_MERCHANT"}""", Encoding.UTF8, "application/problem+json"),
        });

        var result = await CreateClient(bank).CreatePaymentRequestAsync(_request, CancellationToken);

        Assert.Equal(BankPaymentRequestOutcome.Rejected, result.Outcome);
        Assert.Equal(422, result.StatusCode);
        Assert.Equal("UNKNOWN_MERCHANT", result.ErrorCode);
        Assert.Single(bank.Requests);
    }

    private static HttpResponseMessage Created(Guid paymentId) =>
        new(HttpStatusCode.Created)
        {
            Content = JsonContent.Create(new { paymentId, paymentUrl = $"https://bank.test/pay/{paymentId}" }),
        };

    private static BankClient CreateClient(StubHandler bank)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Card:BankBaseAddress"] = "https://bank.test",
                ["Card:KeyId"] = GoldenVector.KeyId,
                ["Card:Secret"] = GoldenVector.Secret,
            })
            .Build();

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddSingleton<TimeProvider>(new FixedTimeProvider(DateTimeOffset.FromUnixTimeSeconds(GoldenVector.Created)))
            .AddCardPayments();
        services.AddHttpClient<BankClient>().ConfigurePrimaryHttpMessageHandler(() => bank);

        return services.BuildServiceProvider().GetRequiredService<BankClient>();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed record SentRequest(string Path, string Body, Dictionary<string, string> Headers);

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<SentRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new SentRequest(
                request.RequestUri!.AbsolutePath,
                body,
                request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value))));

            return respond(request);
        }
    }
}

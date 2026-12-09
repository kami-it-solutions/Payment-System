using Parking.Application.Payments;

namespace Parking.IntegrationTests;

internal sealed class StubPspClient : IPspClient
{
    public PspTransactionOutcome NextOutcome { get; set; } = PspTransactionOutcome.Initiated;

    public List<PspTransactionRequest> Requests { get; } = [];

    public Task<PspTransactionResult> InitiateTransactionAsync(PspTransactionRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        var transactionId = Guid.NewGuid();

        return Task.FromResult(NextOutcome switch
        {
            PspTransactionOutcome.Initiated =>
                PspTransactionResult.Initiated(transactionId, new Uri($"https://checkout.test/pay/{transactionId}")),
            PspTransactionOutcome.Rejected => PspTransactionResult.Rejected(409, "IDEMPOTENCY_CONFLICT"),
            _ => PspTransactionResult.Unavailable,
        });
    }
}

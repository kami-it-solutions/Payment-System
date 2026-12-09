using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Parking.Application.Payments;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Parking.Infrastructure.Psp;

internal sealed class PspClient(HttpClient http) : IPspClient
{
    private const string TransactionsPath = "/api/merchant/transactions";

    public async Task<PspTransactionResult> InitiateTransactionAsync(
        PspTransactionRequest request, CancellationToken cancellationToken)
    {
        var body = new InitiateTransactionBody(
            request.MerchantOrderId, request.MerchantTimestamp, request.Amount.FormatAmount(), request.Amount.Currency);

        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync(TransactionsPath, body, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutRejectedException or BrokenCircuitException)
        {
            return PspTransactionResult.Unavailable;
        }

        using (response)
        {
            var statusCode = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                var initiated = await response.Content.ReadFromJsonAsync<TransactionInitiated>(cancellationToken);
                return initiated is null
                    ? PspTransactionResult.Rejected(statusCode, null)
                    : PspTransactionResult.Initiated(initiated.TransactionId, initiated.CheckoutUrl);
            }

            if (IsTransient(response.StatusCode))
            {
                return PspTransactionResult.Unavailable;
            }

            return PspTransactionResult.Rejected(statusCode, await ReadErrorCodeAsync(response, cancellationToken));
        }
    }

    private static bool IsTransient(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests || (int)statusCode >= 500;

    private static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemCode>(cancellationToken);
            return problem?.Code;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record InitiateTransactionBody(
        string MerchantOrderId, DateTimeOffset MerchantTimestamp, string Amount, string Currency);

    private sealed record TransactionInitiated(Guid TransactionId, Uri CheckoutUrl);

    private sealed record ProblemCode(string? Code);
}

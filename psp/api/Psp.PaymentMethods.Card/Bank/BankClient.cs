using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Psp.PaymentMethods.Card.Bank;

internal sealed class BankClient(HttpClient http)
{
    private const string PaymentRequestsPath = "/api/psp/payment-requests";

    public async Task<BankPaymentRequestResult> CreatePaymentRequestAsync(
        BankPaymentRequest request, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync(PaymentRequestsPath, request, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutRejectedException or BrokenCircuitException)
        {
            return BankPaymentRequestResult.Unavailable;
        }

        using (response)
        {
            var statusCode = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                var created = await response.Content.ReadFromJsonAsync<PaymentRequestCreated>(cancellationToken);
                return created is null
                    ? BankPaymentRequestResult.Rejected(statusCode, null)
                    : BankPaymentRequestResult.Created(created.PaymentId, created.PaymentUrl);
            }

            if (IsTransient(response.StatusCode))
            {
                return BankPaymentRequestResult.Unavailable;
            }

            return BankPaymentRequestResult.Rejected(statusCode, await ReadErrorCodeAsync(response, cancellationToken));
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

    private sealed record PaymentRequestCreated(Guid PaymentId, Uri PaymentUrl);

    private sealed record ProblemCode(string? Code);
}

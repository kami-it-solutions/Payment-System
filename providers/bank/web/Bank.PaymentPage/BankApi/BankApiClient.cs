using System.Globalization;
using System.Net;
using System.Text.Json;
using Polly.Timeout;

namespace Bank.PaymentPage.BankApi;

internal sealed partial class BankApiClient(HttpClient http, ILogger<BankApiClient> logger)
{
    public async Task<PaymentLookup> GetPaymentAsync(Guid paymentId, CancellationToken cancellationToken)
    {
        var path = PaymentPath(paymentId);
        try
        {
            using var response = await http.GetAsync(path, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return PaymentLookup.NotFound;
            }

            if (!response.IsSuccessStatusCode)
            {
                LogUnexpectedStatus((int)response.StatusCode);
                return PaymentLookup.Unavailable;
            }

            var payment = await response.Content.ReadFromJsonAsync<PaymentDetails>(cancellationToken);
            return payment is null ? PaymentLookup.Unavailable : PaymentLookup.Found(payment);
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutRejectedException or JsonException)
        {
            LogUnreachable(exception);
            return PaymentLookup.Unavailable;
        }
    }

    public async Task<CardPayment> PayAsync(Guid paymentId, CardPaymentRequest card, CancellationToken cancellationToken)
    {
        var path = PaymentPath(paymentId) + "/card-payment";
        try
        {
            using var response = await http.PostAsJsonAsync(path, card, cancellationToken);
            switch (response.StatusCode)
            {
                case HttpStatusCode.NotFound:
                    return CardPayment.NotFound;
                case HttpStatusCode.Conflict:
                    return CardPayment.Expired;
            }

            if (!response.IsSuccessStatusCode)
            {
                LogUnexpectedPaymentStatus((int)response.StatusCode);
                return CardPayment.Unavailable;
            }

            var result = await response.Content.ReadFromJsonAsync<CardPaymentResult>(cancellationToken);
            return result is null ? CardPayment.Unavailable : CardPayment.Completed(result);
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutRejectedException or JsonException)
        {
            LogPaymentUnreachable(exception);
            return CardPayment.Unavailable;
        }
    }

    private static string PaymentPath(Guid paymentId) =>
        string.Create(CultureInfo.InvariantCulture, $"api/payment-page/payment-requests/{paymentId:D}");

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bank.Api answered the payment lookup with status {StatusCode}.")]
    private partial void LogUnexpectedStatus(int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bank.Api could not be reached for a payment lookup.")]
    private partial void LogUnreachable(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bank.Api answered the card payment with status {StatusCode}.")]
    private partial void LogUnexpectedPaymentStatus(int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bank.Api could not be reached for a card payment.")]
    private partial void LogPaymentUnreachable(Exception exception);
}

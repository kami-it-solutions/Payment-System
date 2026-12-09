using System.Net.Http.Headers;
using System.Text.Json;
using Bank.Api.Authentication;
using Bank.Application;
using Bank.Application.Acquiring;
using Bank.Domain.Acquiring;
using Microsoft.EntityFrameworkCore;

namespace Bank.Api.Acquiring;

// Sends the signed result once with one retry. A lost callback is recovered later by the PSP's status query.
internal sealed partial class PspResultNotifier(
    HttpClient http,
    IBankDbContext db,
    IPspSecretProtector secretProtector,
    TimeProvider timeProvider,
    ILogger<PspResultNotifier> logger) : IPspResultNotifier
{
    private const int MaxAttempts = 2;
    private static readonly TimeSpan _attemptTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan _retryDelay = TimeSpan.FromMilliseconds(500);

    public async Task NotifyAsync(Guid paymentRequestId, CancellationToken cancellationToken)
    {
        var row = await db.Set<PaymentRequest>().AsNoTracking()
            .Where(p => p.Id == paymentRequestId)
            .Join(db.Set<Merchant>(), p => p.MerchantId, m => m.Id, (p, m) => new { Request = p, Merchant = m })
            .Join(db.Set<Psp>(), x => x.Merchant.PspId, s => s.Id, (x, s) => new { x.Request, x.Merchant, s.CallbackUrl })
            .SingleAsync(cancellationToken);

        var credential = await db.Set<PspCredential>().AsNoTracking()
            .Where(c => c.PspId == row.Merchant.PspId && c.Status == PspCredentialStatus.Active)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (credential is null)
        {
            LogNoCredential(logger, paymentRequestId);
            return;
        }

        var request = row.Request;
        var body = JsonSerializer.SerializeToUtf8Bytes(
            new PspPaymentResultBody(
                row.Merchant.MerchantId,
                request.Stan,
                request.PspTimestamp,
                request.Id,
                request.Status.ToString(),
                request.ResultCode,
                request.Amount.FormatAmount(),
                request.Amount.Currency,
                request.GlobalTransactionId!.Value,
                request.AcquirerTimestamp!.Value),
            JsonSerializerOptions.Web);
        var secret = secretProtector.Unprotect(credential.KeyId, credential.EncryptedSecret);
        var callbackUrl = new Uri(row.CallbackUrl);

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            if (await TrySendAsync(paymentRequestId, callbackUrl, body, credential.KeyId, secret, attempt, cancellationToken))
            {
                return;
            }

            if (attempt < MaxAttempts)
            {
                await Task.Delay(_retryDelay, timeProvider, cancellationToken);
            }
        }
    }

    // Returns true when the result reached the PSP or a retry cannot help.
    private async Task<bool> TrySendAsync(
        Guid paymentRequestId, Uri callbackUrl, byte[] body, string keyId, byte[] secret, int attempt, CancellationToken cancellationToken)
    {
        var headers = PspSignature.Create(
            HttpMethod.Post.Method, callbackUrl, body, timeProvider.GetUtcNow().ToUnixTimeSeconds(), keyId, secret);
        using var message = new HttpRequestMessage(HttpMethod.Post, callbackUrl) { Content = new ByteArrayContent(body) };
        message.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        message.Headers.TryAddWithoutValidation(PspSignature.ContentDigestHeader, headers.ContentDigest);
        message.Headers.TryAddWithoutValidation(PspSignature.InputHeader, headers.SignatureInput);
        message.Headers.TryAddWithoutValidation(PspSignature.SignatureHeader, headers.Signature);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_attemptTimeout);

        try
        {
            using var response = await http.SendAsync(message, timeout.Token);
            var status = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                LogDelivered(logger, paymentRequestId, attempt);
                return true;
            }

            LogRejected(logger, paymentRequestId, attempt, status);
            return status is >= 400 and < 500 and not (408 or 429);
        }
        catch (Exception exception) when (exception is HttpRequestException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogUnreachable(logger, exception, paymentRequestId, attempt);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "PSP received the result of payment {PaymentId} on attempt {Attempt}.")]
    private static partial void LogDelivered(ILogger logger, Guid paymentId, int attempt);

    [LoggerMessage(Level = LogLevel.Warning, Message = "PSP answered the result of payment {PaymentId} on attempt {Attempt} with status {StatusCode}.")]
    private static partial void LogRejected(ILogger logger, Guid paymentId, int attempt, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "PSP could not be reached with the result of payment {PaymentId} on attempt {Attempt}.")]
    private static partial void LogUnreachable(ILogger logger, Exception exception, Guid paymentId, int attempt);

    [LoggerMessage(Level = LogLevel.Error, Message = "No active PSP credential to sign the result of payment {PaymentId}.")]
    private static partial void LogNoCredential(ILogger logger, Guid paymentId);
}

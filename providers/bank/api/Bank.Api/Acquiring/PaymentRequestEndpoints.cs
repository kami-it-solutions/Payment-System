using System.Diagnostics;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Bank.Api.Authentication;
using Bank.Application.Acquiring.CreatePaymentRequest;
using Bank.Domain.Common;
using Microsoft.Extensions.Options;

namespace Bank.Api.Acquiring;

internal static partial class PaymentRequestEndpoints
{
    private const int MerchantIdMaxLength = 32;
    private const int DisplayNameMaxLength = 200;

    public static IEndpointRouteBuilder MapPaymentRequestEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/payment-requests", CreateAsync);

        return app;
    }

    private static async Task<IResult> CreateAsync(
        CreatePaymentRequestBody body,
        ClaimsPrincipal user,
        CreatePaymentRequestHandler handler,
        IOptions<PaymentPageOptions> paymentPage,
        CancellationToken cancellationToken)
    {
        var errors = Validate(body, out var amount);
        if (errors.Count > 0)
        {
            return ApiErrors.Validation(errors);
        }

        var command = new CreatePaymentRequestCommand(
            user.GetPspId(), body.MerchantId!, body.Stan!, body.PspTimestamp!.Value, amount!, body.MerchantDisplayName!);
        var result = await handler.HandleAsync(command, cancellationToken);

        return result.Outcome switch
        {
            CreatePaymentRequestOutcome.Created =>
                TypedResults.Created((string?)null, ToResponse(result.PaymentId, paymentPage.Value)),
            CreatePaymentRequestOutcome.AlreadyExists => TypedResults.Ok(ToResponse(result.PaymentId, paymentPage.Value)),
            CreatePaymentRequestOutcome.UnknownMerchant =>
                ApiErrors.Problem(StatusCodes.Status422UnprocessableEntity, ApiErrors.UnknownMerchant),
            CreatePaymentRequestOutcome.IdempotencyConflict =>
                ApiErrors.Problem(StatusCodes.Status409Conflict, ApiErrors.IdempotencyConflict),
            _ => throw new UnreachableException(),
        };
    }

    private static PaymentRequestResponse ToResponse(Guid paymentId, PaymentPageOptions options) =>
        new(paymentId, new Uri(options.BaseUrl!, $"/pay/{paymentId}"));

    private static Dictionary<string, string[]> Validate(CreatePaymentRequestBody body, out Money? amount)
    {
        var errors = new Dictionary<string, string[]>();
        amount = null;

        CheckText(errors, "merchantId", body.MerchantId, MerchantIdMaxLength);
        CheckText(errors, "merchantDisplayName", body.MerchantDisplayName, DisplayNameMaxLength);

        if (string.IsNullOrEmpty(body.Stan))
        {
            errors["stan"] = [ApiErrors.Required];
        }
        else if (!StanPattern().IsMatch(body.Stan))
        {
            errors["stan"] = [ApiErrors.InvalidFormat];
        }

        if (body.PspTimestamp is null)
        {
            errors["pspTimestamp"] = [ApiErrors.Required];
        }

        if (string.IsNullOrEmpty(body.Currency))
        {
            errors["currency"] = [ApiErrors.Required];
        }
        else if (!Money.IsSupportedCurrency(body.Currency))
        {
            errors["currency"] = [ApiErrors.UnsupportedCurrency];
        }

        if (string.IsNullOrEmpty(body.Amount))
        {
            errors["amount"] = [ApiErrors.Required];
        }
        else if (!errors.ContainsKey("currency"))
        {
            if (!Money.TryParse(body.Amount, body.Currency!, out amount))
            {
                errors["amount"] = [ApiErrors.InvalidFormat];
            }
            else if (amount.Amount <= 0)
            {
                errors["amount"] = [ApiErrors.NotPositive];
            }
        }

        return errors;
    }

    private static void CheckText(Dictionary<string, string[]> errors, string field, string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[field] = [ApiErrors.Required];
        }
        else if (value.Length > maxLength)
        {
            errors[field] = [ApiErrors.TooLong];
        }
    }

    [GeneratedRegex(@"^[0-9]{6}\z")]
    private static partial Regex StanPattern();
}

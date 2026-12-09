using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Parking.Application.Orders.CreateOrder;
using Parking.Application.Orders.GetOrderStatus;
using Parking.Application.Users;
using Parking.Domain.Common;
using Parking.Domain.Orders;

namespace Parking.Api.Orders;

internal static partial class OrderEndpoints
{
    private const int MaxDurationMinutes = 24 * 60;

    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/", CreateAsync);
        app.MapGet("/by-merchant-order-id/{merchantOrderId}", GetStatusAsync);

        return app;
    }

    private static async Task<IResult> CreateAsync(
        CreateOrderBody body,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CreateOrderHandler handler,
        CancellationToken cancellationToken)
    {
        var errors = Validate(body, idempotencyKey, out var pricing, out var shownPrice);
        if (errors.Count > 0)
        {
            return ApiErrors.Validation(errors);
        }

        var command = new CreateOrderCommand(
            DemoUser.Id,
            idempotencyKey!,
            body.ZoneId!.Value,
            body.VehicleId!.Value,
            pricing,
            pricing == OrderPricing.Hourly ? (short)body.DurationMinutes!.Value : null,
            shownPrice!);
        var result = await handler.HandleAsync(command, cancellationToken);

        return result.Outcome switch
        {
            CreateOrderOutcome.Created => TypedResults.Created((string?)null, ToResponse(result)),
            CreateOrderOutcome.AlreadyExists => TypedResults.Ok(ToResponse(result)),
            CreateOrderOutcome.ZoneNotFound => ApiErrors.Problem(StatusCodes.Status404NotFound, ApiErrors.ZoneNotFound),
            CreateOrderOutcome.VehicleNotFound => ApiErrors.Problem(StatusCodes.Status404NotFound, ApiErrors.VehicleNotFound),
            CreateOrderOutcome.OutsidePaidHours =>
                ApiErrors.Problem(StatusCodes.Status422UnprocessableEntity, ApiErrors.OutsidePaidHours),
            CreateOrderOutcome.DurationNotAllowed =>
                ApiErrors.Problem(StatusCodes.Status422UnprocessableEntity, ApiErrors.DurationNotAllowed),
            CreateOrderOutcome.PriceChanged => ApiErrors.Problem(
                StatusCodes.Status409Conflict,
                ApiErrors.PriceChanged,
                new() { ["amount"] = result.CurrentPrice!.FormatAmount(), ["currency"] = result.CurrentPrice.Currency }),
            CreateOrderOutcome.ActiveSessionExists =>
                ApiErrors.Problem(StatusCodes.Status409Conflict, ApiErrors.ActiveSessionExists),
            CreateOrderOutcome.IdempotencyConflict =>
                ApiErrors.Problem(StatusCodes.Status409Conflict, ApiErrors.IdempotencyConflict),
            CreateOrderOutcome.ProviderUnavailable =>
                ApiErrors.Problem(StatusCodes.Status503ServiceUnavailable, ApiErrors.PaymentProviderUnavailable),
            CreateOrderOutcome.ProviderError =>
                ApiErrors.Problem(StatusCodes.Status502BadGateway, ApiErrors.PaymentProviderError),
            _ => throw new UnreachableException(),
        };
    }

    private static async Task<IResult> GetStatusAsync(
        string merchantOrderId,
        GetOrderStatusHandler handler,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        response.Headers.CacheControl = "no-store";

        var details = await handler.HandleAsync(DemoUser.Id, merchantOrderId, cancellationToken);
        if (details is null)
        {
            return ApiErrors.Problem(StatusCodes.Status404NotFound, ApiErrors.OrderNotFound);
        }

        return TypedResults.Ok(new OrderStatusResponse(
            details.OrderId,
            details.Status.ToString(),
            details.ZoneName,
            details.Plate,
            details.Amount.FormatAmount(),
            details.Amount.Currency,
            details.Session is { } session ? new OrderSessionResponse(session.StartsAt, session.EndsAt) : null));
    }

    private static CreateOrderResponse ToResponse(CreateOrderResult result) => new(result.OrderId, result.CheckoutUrl!);

    private static Dictionary<string, string[]> Validate(
        CreateOrderBody body, string? idempotencyKey, out OrderPricing pricing, out Money? shownPrice)
    {
        var errors = new Dictionary<string, string[]>();
        pricing = OrderPricing.Hourly;
        shownPrice = null;

        if (string.IsNullOrEmpty(idempotencyKey))
        {
            errors["Idempotency-Key"] = [ApiErrors.Required];
        }
        else if (!IdempotencyKeyPattern().IsMatch(idempotencyKey))
        {
            errors["Idempotency-Key"] = [ApiErrors.InvalidFormat];
        }

        if (body.ZoneId is null)
        {
            errors["zoneId"] = [ApiErrors.Required];
        }

        if (body.VehicleId is null)
        {
            errors["vehicleId"] = [ApiErrors.Required];
        }

        if (string.IsNullOrEmpty(body.Pricing))
        {
            errors["pricing"] = [ApiErrors.Required];
        }
        else if (!Enum.TryParse(body.Pricing, ignoreCase: false, out pricing) || !Enum.IsDefined(pricing))
        {
            errors["pricing"] = [ApiErrors.InvalidFormat];
        }

        if (pricing == OrderPricing.Hourly && body.DurationMinutes is null)
        {
            errors["durationMinutes"] = [ApiErrors.Required];
        }
        else if (body.DurationMinutes is < 1 or > MaxDurationMinutes)
        {
            errors["durationMinutes"] = [ApiErrors.InvalidFormat];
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
        else if (!errors.ContainsKey("currency") && !Money.TryParse(body.Amount, body.Currency!, out shownPrice))
        {
            errors["amount"] = [ApiErrors.InvalidFormat];
        }

        return errors;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_-]{1,64}\z")]
    private static partial Regex IdempotencyKeyPattern();
}

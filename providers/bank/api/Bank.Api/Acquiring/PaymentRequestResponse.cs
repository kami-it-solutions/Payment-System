namespace Bank.Api.Acquiring;

internal sealed record PaymentRequestResponse(Guid PaymentId, Uri PaymentUrl);

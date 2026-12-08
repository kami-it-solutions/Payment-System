namespace Psp.Application.Payments.StartPayment;

public sealed record StartPaymentCommand(Guid TransactionId, string PaymentMethodCode);

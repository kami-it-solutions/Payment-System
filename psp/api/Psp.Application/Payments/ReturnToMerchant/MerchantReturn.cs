namespace Psp.Application.Payments.ReturnToMerchant;

public sealed record MerchantReturn(string Url, string MerchantOrderId, MerchantReturnStatus Status);

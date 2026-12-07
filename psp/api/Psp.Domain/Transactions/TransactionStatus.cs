namespace Psp.Domain.Transactions;

public enum TransactionStatus
{
    Initiated,
    Processing,
    Succeeded,
    Failed,
    Error,
    Expired,
}

namespace Parking.Application.Payments;

public interface IPspClient
{
    Task<PspTransactionResult> InitiateTransactionAsync(PspTransactionRequest request, CancellationToken cancellationToken);
}

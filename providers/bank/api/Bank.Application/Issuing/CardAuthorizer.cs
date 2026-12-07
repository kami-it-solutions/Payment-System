using System.Security.Cryptography;
using System.Text;
using Bank.Domain.Acquiring;
using Bank.Domain.Common;
using Bank.Domain.Issuing;
using Microsoft.EntityFrameworkCore;

namespace Bank.Application.Issuing;

public sealed class CardAuthorizer(IBankDbContext db, IPanHasher panHasher, ISecurityCodeCalculator securityCodes)
{
    public async Task<CardAuthorization> AuthorizeAsync(
        Guid paymentRequestId, CardDetails details, Money amount, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var panHash = panHasher.Hash(details.Pan);
        var found = await db.Set<Card>().AsNoTracking()
            .Where(c => c.PanHash == panHash)
            .Join(db.Set<Account>(), c => c.AccountId, a => a.Id, (c, a) => new { Card = c, a.Currency })
            .SingleOrDefaultAsync(cancellationToken);

        if (found is null)
        {
            return CardAuthorization.Declined(PaymentResultCode.InvalidCardData, null);
        }

        var card = found.Card;
        if (!MatchesCard(card, details, now))
        {
            return CardAuthorization.Declined(PaymentResultCode.InvalidCardData, card.Id);
        }

        if (card.Status != CardStatus.Active)
        {
            return CardAuthorization.Declined(PaymentResultCode.CardBlocked, card.Id);
        }

        if (found.Currency != amount.Currency)
        {
            return CardAuthorization.Failed(PaymentResultCode.CurrencyNotSupported, card.Id);
        }

        var reserved = await db.Set<Account>()
            .Where(a => a.Id == card.AccountId && a.AvailableBalance >= amount.Amount)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(a => a.AvailableBalance, a => a.AvailableBalance - amount.Amount),
                cancellationToken);

        if (reserved == 0)
        {
            return CardAuthorization.Declined(PaymentResultCode.InsufficientFunds, card.Id);
        }

        db.Set<Reservation>().Add(Reservation.Create(Guid.CreateVersion7(now), paymentRequestId, card.AccountId, amount, now));
        return CardAuthorization.Approved(card.Id);
    }

    private bool MatchesCard(Card card, CardDetails details, DateTimeOffset now)
    {
        var sameExpiry = card.ExpiryMonth == details.ExpiryMonth && card.ExpiryYear == details.ExpiryYear;
        var notExpired = (card.ExpiryYear * 12) + card.ExpiryMonth >= (now.Year * 12) + now.Month;
        var expectedCode = securityCodes.Calculate(details.Pan, card.ExpiryMonth, card.ExpiryYear);
        var sameCode = CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(expectedCode), Encoding.ASCII.GetBytes(details.SecurityCode));

        return sameExpiry && notExpired && sameCode;
    }
}

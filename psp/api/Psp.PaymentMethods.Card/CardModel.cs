using Microsoft.EntityFrameworkCore;

namespace Psp.PaymentMethods.Card;

public static class CardModel
{
    public const string StanSequence = "card_stan";
    public const int StanMinValue = 1;
    public const int StanMaxValue = 999_999;

    public static ModelBuilder ApplyCardPaymentModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<int>(StanSequence)
            .StartsAt(StanMinValue)
            .HasMin(StanMinValue)
            .HasMax(StanMaxValue)
            .IsCyclic();

        return modelBuilder.ApplyConfigurationsFromAssembly(typeof(CardModel).Assembly);
    }
}

using System.Globalization;
using Bank.Application.Issuing;

namespace Bank.Migrator.Seeding;

internal sealed class TestCardPrinter(ISecurityCodeCalculator securityCodeCalculator)
{
    public void Print(TextWriter writer)
    {
        writer.WriteLine("Brand       PAN                  Expiry  Code  Holder            Balance");

        foreach (var c in SeedData.Cardholders)
        {
            var code = securityCodeCalculator.Calculate(c.Pan, c.ExpiryMonth, c.ExpiryYear);
            writer.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"{c.Brand,-11} {FormatPan(c.Pan),-20} {c.ExpiryMonth:D2}/{c.ExpiryYear % 100:D2}   {code}   {c.HolderName,-17} {c.Balance:0.00} {c.Currency}"));
        }
    }

    private static string FormatPan(string pan) => string.Join(' ', pan.Chunk(4).Select(chunk => new string(chunk)));
}

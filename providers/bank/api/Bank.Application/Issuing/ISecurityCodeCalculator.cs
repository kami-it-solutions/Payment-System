namespace Bank.Application.Issuing;

public interface ISecurityCodeCalculator
{
    string Calculate(string pan, int expiryMonth, int expiryYear);
}

namespace Bank.Application.Issuing;

public interface IPanHasher
{
    byte[] Hash(string pan);
}

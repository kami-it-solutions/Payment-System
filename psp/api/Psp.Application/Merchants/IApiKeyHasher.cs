namespace Psp.Application.Merchants;

public interface IApiKeyHasher
{
    byte[] Hash(string secret);
}

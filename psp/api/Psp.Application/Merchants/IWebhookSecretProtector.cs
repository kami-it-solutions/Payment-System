namespace Psp.Application.Merchants;

public interface IWebhookSecretProtector
{
    byte[] Protect(string keyId, byte[] secret);
    byte[] Unprotect(string keyId, byte[] protectedSecret);
}

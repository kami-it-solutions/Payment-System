namespace Bank.Application.Acquiring;

public interface IPspSecretProtector
{
    byte[] Protect(string keyId, byte[] secret);
    byte[] Unprotect(string keyId, byte[] protectedSecret);
}

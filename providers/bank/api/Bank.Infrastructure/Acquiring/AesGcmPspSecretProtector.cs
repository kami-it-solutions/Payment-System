using System.Security.Cryptography;
using System.Text;
using Bank.Application.Acquiring;
using Microsoft.Extensions.Options;

namespace Bank.Infrastructure.Acquiring;

// Stored as nonce, ciphertext and tag. The key id is associated data, so a secret only decrypts on its own row.
internal sealed class AesGcmPspSecretProtector(IOptions<AcquiringKeysOptions> options) : IPspSecretProtector
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _key = HKDF.DeriveKey(
        HashAlgorithmName.SHA256,
        Encoding.UTF8.GetBytes(options.Value.CredentialEncryptionKey),
        outputLength: 32,
        info: "psp-credential"u8.ToArray());

    public byte[] Protect(string keyId, byte[] secret)
    {
        var result = new byte[NonceSize + secret.Length + TagSize];
        var nonce = result.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(
            nonce, secret, result.AsSpan(NonceSize, secret.Length), result.AsSpan(NonceSize + secret.Length),
            Encoding.UTF8.GetBytes(keyId));

        return result;
    }

    public byte[] Unprotect(string keyId, byte[] protectedSecret)
    {
        var length = protectedSecret.Length - NonceSize - TagSize;
        if (length < 0)
        {
            throw new CryptographicException("The protected secret is too short.");
        }

        var secret = new byte[length];
        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(
            protectedSecret.AsSpan(0, NonceSize), protectedSecret.AsSpan(NonceSize, length),
            protectedSecret.AsSpan(NonceSize + length), secret, Encoding.UTF8.GetBytes(keyId));

        return secret;
    }
}

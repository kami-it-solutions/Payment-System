using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Psp.Application.Merchants;

namespace Psp.Infrastructure.Merchants;

// Stored as nonce, ciphertext and tag. The key id is associated data, so a secret only decrypts with its own key id.
internal sealed class AesGcmWebhookSecretProtector(IOptions<WebhookKeysOptions> options) : IWebhookSecretProtector
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _key = HKDF.DeriveKey(
        HashAlgorithmName.SHA256,
        Encoding.UTF8.GetBytes(options.Value.EncryptionKey),
        outputLength: 32,
        info: "merchant-webhook-secret"u8.ToArray());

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

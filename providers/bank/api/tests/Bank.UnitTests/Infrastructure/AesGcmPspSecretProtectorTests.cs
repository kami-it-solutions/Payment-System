using System.Security.Cryptography;
using Bank.Infrastructure.Acquiring;
using Microsoft.Extensions.Options;

namespace Bank.UnitTests.Infrastructure;

public sealed class AesGcmPspSecretProtectorTests
{
    private readonly AesGcmPspSecretProtector _protector =
        new(Options.Create(new AcquiringKeysOptions { CredentialEncryptionKey = new string('k', 64) }));

    [Fact]
    public void UnprotectReturnsTheOriginalSecret()
    {
        var secret = "shared-secret"u8.ToArray();

        Assert.Equal(secret, _protector.Unprotect("psp-key-1", _protector.Protect("psp-key-1", secret)));
    }

    [Fact]
    public void UnprotectFailsForAnotherKeyId()
    {
        var protectedSecret = _protector.Protect("psp-key-1", "shared-secret"u8.ToArray());

        Assert.ThrowsAny<CryptographicException>(() => _protector.Unprotect("psp-key-2", protectedSecret));
    }

    [Fact]
    public void ProtectUsesAFreshNonceEachTime() =>
        Assert.NotEqual(
            _protector.Protect("psp-key-1", "shared-secret"u8.ToArray()),
            _protector.Protect("psp-key-1", "shared-secret"u8.ToArray()));
}

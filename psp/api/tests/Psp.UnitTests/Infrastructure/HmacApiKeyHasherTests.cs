using Microsoft.Extensions.Options;
using Psp.Infrastructure.Merchants;

namespace Psp.UnitTests.Infrastructure;

public sealed class HmacApiKeyHasherTests
{
    private static HmacApiKeyHasher CreateHasher(char keyCharacter) =>
        new(Options.Create(new ApiKeyOptions { HashKey = new string(keyCharacter, 64) }));

    [Fact]
    public void HashIsTheSameForTheSameSecret() =>
        Assert.Equal(CreateHasher('k').Hash("secret"), CreateHasher('k').Hash("secret"));

    [Fact]
    public void HashDependsOnTheServerKey() =>
        Assert.NotEqual(CreateHasher('k').Hash("secret"), CreateHasher('m').Hash("secret"));

    [Fact]
    public void HashHasTheSha256Length() => Assert.Equal(32, CreateHasher('k').Hash("secret").Length);
}

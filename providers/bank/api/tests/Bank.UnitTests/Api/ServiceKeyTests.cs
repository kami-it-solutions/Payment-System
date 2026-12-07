using Bank.Api.Authentication;

namespace Bank.UnitTests.Api;

public sealed class ServiceKeyTests
{
    [Theory]
    [InlineData("Bearer abc", true, "abc")]
    [InlineData("Bearer ", false, "")]
    [InlineData("bearer abc", false, "")]
    [InlineData("Basic abc", false, "")]
    [InlineData(null, false, "")]
    public void ReadsOnlyABearerKey(string? header, bool expected, string expectedKey)
    {
        Assert.Equal(expected, ServiceKey.TryReadBearer(header, out var key));
        Assert.Equal(expectedKey, key);
    }

    [Fact]
    public void MatchesOnlyTheSameKey()
    {
        Assert.True(ServiceKey.Matches("secret-key", "secret-key"));
        Assert.False(ServiceKey.Matches("secret-key", "secret-kez"));
        Assert.False(ServiceKey.Matches("secret-key", "secret"));
    }
}

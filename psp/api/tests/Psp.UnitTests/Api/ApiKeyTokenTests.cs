using Psp.Api.Authentication;

namespace Psp.UnitTests.Api;

public sealed class ApiKeyTokenTests
{
    private const string Secret = "AbCdEf0123456789AbCdEf0123456789";

    [Fact]
    public void ReadsTheKeyIdAndSecret()
    {
        Assert.True(ApiKeyToken.TryParse($"Bearer psp_parking-key-1_{Secret}", out var keyId, out var secret));
        Assert.Equal("parking-key-1", keyId);
        Assert.Equal(Secret, secret);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bearer psp_parking-key-1_" + Secret)]
    [InlineData("Basic psp_parking-key-1_" + Secret)]
    [InlineData("Bearer parking-key-1_" + Secret)]
    [InlineData("Bearer psp_parking-key-1")]
    [InlineData("Bearer psp_parking_key_" + Secret)]
    [InlineData("Bearer psp_parking-key-1_short")]
    [InlineData("Bearer psp_parking-key-1_" + Secret + " ")]
    public void RejectsOtherShapes(string? header) => Assert.False(ApiKeyToken.TryParse(header, out _, out _));
}

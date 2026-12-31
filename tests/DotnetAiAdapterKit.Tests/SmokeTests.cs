using Xunit;

namespace DotnetAiAdapterKit.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void KitInfo_ExposesVersion()
    {
        Assert.Equal("DotnetAiAdapterKit", KitInfo.Name);
        Assert.False(string.IsNullOrWhiteSpace(KitInfo.Version));
    }
}

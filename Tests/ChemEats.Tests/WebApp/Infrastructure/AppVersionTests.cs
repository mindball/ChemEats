using WebApp.Infrastructure;

namespace ChemEats.Tests.WebApp.Infrastructure;

public class AppVersionTests
{
    [Theory]
    [InlineData("v1.0.14", "v1.0.14")]
    [InlineData(" v1.0.14-3-gabc1234 ", "v1.0.14-3-gabc1234")]
    public void Resolve_WhenVersionIsSet_ShouldReturnTrimmedVersion(string informationalVersion, string expected)
    {
        Assert.Equal(expected, AppVersion.Resolve(informationalVersion));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Resolve_WhenVersionIsMissing_ShouldReturnUnknown(string? informationalVersion)
    {
        Assert.Equal(AppVersion.Unknown, AppVersion.Resolve(informationalVersion));
    }
}

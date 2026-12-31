using Bunit;
using ChemEats.Tests.TestInfrastructure;
using WebApp.Components;
using WebApp.Infrastructure;

namespace ChemEats.Tests.WebApp.Components;

public class AppVersionBadgeTests : LocalizedTestContext
{
    [Fact]
    public void AppVersionBadge_WhenRendered_ShouldShowCurrentVersion()
    {
        IRenderedComponent<AppVersionBadge> component = Render<AppVersionBadge>();

        Assert.Equal(AppVersion.Current, component.Find("div.app-version").TextContent);
    }
}

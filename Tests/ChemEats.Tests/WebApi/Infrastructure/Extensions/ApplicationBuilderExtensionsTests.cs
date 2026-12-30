using MenuParser.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Shared;
using WebApi.Infrastructure.Extensions;

namespace ChemEats.Tests.WebApi.Infrastructure.Extensions;

public class ApplicationBuilderExtensionsTests
{
    [Fact]
    public void MapAppEndpoints_WhenMapped_ShouldExposeOnlyKnownRoutesWithoutAuthorization()
    {
        List<string> anonymousRoutes = GetAppEndpoints()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null
                               || endpoint.Metadata.GetMetadata<IAuthorizeData>() is null)
            .Select(endpoint => endpoint.RoutePattern.RawText!.Trim('/'))
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal([ApiRoutes.Employees.Login, $"{ApiRoutes.Menus.Base}/{ApiRoutes.Menus.Active}", "robots.txt"], anonymousRoutes);
    }

    [Fact]
    public void MapAppEndpoints_WhenMapped_ShouldExposePaymentRoutesOnlyToAdmins()
    {
        List<RouteEndpoint> paymentEndpoints = GetAppEndpoints()
            .Where(endpoint => endpoint.RoutePattern.RawText!.Split('/')[^1] is "pay" or "order-pay" or "pay-all")
            .ToList();

        Assert.NotEmpty(paymentEndpoints);
        Assert.All(paymentEndpoints, endpoint => Assert.Contains(
            endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            authorizeData => authorizeData.Policy == "AdminPolicy"));
    }

    private static List<RouteEndpoint> GetAppEndpoints()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "database=localhost:test.fdb;user=test;password=test"
        });

        builder.Services
            .AddAppDb(builder.Configuration)
            .AddAppEmail(builder.Configuration)
            .AddAppNotifications(builder.Configuration)
            .AddAppMenuAutoFinalize(builder.Configuration)
            .AddAppIdentity()
            .AddAppJwt(builder.Configuration)
            .AddAppRepositories()
            .AddAppMapster()
            .AddAppEmployees(builder.Configuration)
            .AddMenuParser(builder.Configuration);

        WebApplication app = builder.Build();
        app.MapAppEndpoints();

        IEndpointRouteBuilder endpointRouteBuilder = app;

        return endpointRouteBuilder.DataSources
            .SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();
    }
}

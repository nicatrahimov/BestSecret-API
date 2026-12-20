using BestSecret.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AdminRoutesRequireAuthTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private const string AdminPrefix = "api/v1/admin/";
    private const string LoginRoute = "api/v1/admin/auth/login";

    [Fact]
    public void Every_admin_endpoint_except_login_requires_authorization()
    {
        var dataSource = factory.Services.GetRequiredService<EndpointDataSource>();

        var adminEndpoints = dataSource.Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText is { } raw
                        && raw.StartsWith(AdminPrefix, StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(raw, LoginRoute, StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.NotEmpty(adminEndpoints);
        foreach (var endpoint in adminEndpoints)
        {
            Assert.True(
                endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Count > 0,
                $"{endpoint.RoutePattern.RawText} has no authorization.");
            Assert.True(
                endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null,
                $"{endpoint.RoutePattern.RawText} allows anonymous access.");
        }
    }

    [Fact]
    public void Login_is_the_only_anonymous_admin_endpoint()
    {
        var dataSource = factory.Services.GetRequiredService<EndpointDataSource>();

        var anonymous = dataSource.Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith(AdminPrefix, StringComparison.OrdinalIgnoreCase) == true
                        && e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.RoutePattern.RawText)
            .ToList();

        Assert.Equal([LoginRoute], anonymous);
    }
}

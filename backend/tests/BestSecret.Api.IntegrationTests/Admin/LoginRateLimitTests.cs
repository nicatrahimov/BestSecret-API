using System.Net;
using System.Net.Http.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class LoginRateLimitTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    [Fact]
    public async Task Sixth_attempt_in_a_minute_returns_429()
    {
        await using var limited = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                [new("Admin:LoginAttemptsPerMinute", "5")])));
        using var client = limited.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var response = await client.PostAsJsonAsync(
                "api/v1/admin/auth/login",
                new { username = "admin", password = "wrong-password-123" },
                TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        var sixth = await client.PostAsJsonAsync(
            "api/v1/admin/auth/login",
            new { username = "admin", password = "wrong-password-123" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
    }
}

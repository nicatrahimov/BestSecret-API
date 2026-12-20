using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AuthTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private const string LoginUrl = "api/v1/admin/auth/login";
    private const string InvalidDetail = "Invalid username or password.";

    private HttpClient NewClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost")
    });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password) =>
        client.PostAsJsonAsync(LoginUrl, new { username, password }, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Login_with_valid_credentials_sets_cookie_and_me_returns_admin()
    {
        using var client = NewClient();

        var login = await LoginAsync(client, "admin", "admin-test-password");

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var setCookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("bs_admin=", setCookie);
        var attributes = setCookie.ToLowerInvariant();
        Assert.Contains("httponly", attributes);
        Assert.Contains("secure", attributes);
        Assert.Contains("samesite=strict", attributes);
        Assert.Contains("path=/api", attributes);

        var loginBody = await login.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("admin", loginBody.GetProperty("username").GetString());

        var me = await client.GetAsync("api/v1/admin/auth/me", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var meBody = await me.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("admin", meBody.GetProperty("username").GetString());
        Assert.Equal(loginBody.GetProperty("id").GetGuid(), meBody.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401_problem()
    {
        using var client = NewClient();

        var response = await LoginAsync(client, "admin", "wrong-password-123");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(InvalidDetail, body.GetProperty("detail").GetString());
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_with_unknown_user_returns_same_401()
    {
        using var client = NewClient();

        var response = await LoginAsync(client, "nobody", "wrong-password-123");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(InvalidDetail, body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Me_without_cookie_returns_401_problem_json()
    {
        using var client = NewClient();

        var response = await client.GetAsync("api/v1/admin/auth/me", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Me_with_a_forged_cookie_returns_401()
    {
        using var client = NewClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/admin/auth/me");
        request.Headers.Add("Cookie", "bs_admin=not-a-jwt");

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_clears_cookie_then_me_returns_401()
    {
        using var client = NewClient();
        await LoginAsync(client, "admin", "admin-test-password");

        var logout = await client.PostAsync("api/v1/admin/auth/logout", null, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        var setCookie = Assert.Single(logout.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("max-age=0", setCookie);
        Assert.Contains("path=/api", setCookie);

        var me = await client.GetAsync("api/v1/admin/auth/me", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Theory]
    [InlineData("", "admin-test-password")]
    [InlineData("admin", "")]
    public async Task Login_with_missing_fields_returns_400(string username, string password)
    {
        using var client = NewClient();

        var response = await LoginAsync(client, username, password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

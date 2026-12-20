using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AdminUsersTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private const string UsersUrl = "api/v1/admin/users";
    private const string LoginUrl = "api/v1/admin/auth/login";
    private const string MeUrl = "api/v1/admin/auth/me";
    private const string NewPassword = "a-brand-new-password";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private HttpClient NewClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost")
    });

    private async Task<Guid> CreateAdminAsync(HttpClient client, string username, string password)
    {
        var response = await client.PostAsJsonAsync(UsersUrl, new { username, password }, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Null(response.Headers.Location);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);

        return body.GetProperty("id").GetGuid();
    }

    private async Task<HttpClient> LoginAsync(string username, string password)
    {
        var client = NewClient();
        var response = await client.PostAsJsonAsync(LoginUrl, new { username, password }, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return client;
    }

    [Fact]
    public async Task Create_list_and_delete_admin()
    {
        using var client = await factory.CreateAdminClientAsync();
        var username = $"user-{Guid.NewGuid():N}";

        var id = await CreateAdminAsync(client, username, "a-long-password");

        var list = await client.GetFromJsonAsync<JsonElement>(UsersUrl, Ct);
        var created = list.EnumerateArray().Single(u => u.GetProperty("id").GetGuid() == id);
        Assert.Equal(username, created.GetProperty("username").GetString());
        Assert.False(created.TryGetProperty("passwordHash", out _));
        Assert.Contains(list.EnumerateArray(), u => u.GetProperty("username").GetString() == "admin");

        var delete = await client.DeleteAsync($"{UsersUrl}/{id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        list = await client.GetFromJsonAsync<JsonElement>(UsersUrl, Ct);
        Assert.DoesNotContain(list.EnumerateArray(), u => u.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Duplicate_username_differing_in_case_returns_400()
    {
        using var client = await factory.CreateAdminClientAsync();
        var username = $"dup-{Guid.NewGuid():N}";
        await CreateAdminAsync(client, username, "a-long-password");

        var response = await client.PostAsJsonAsync(UsersUrl, new { username = username.ToUpperInvariant(), password = "a-long-password" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(response.Headers.Location);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal("This username is already taken.", body.GetProperty("errors").GetProperty("username")[0].GetString());
    }

    [Fact]
    public async Task Cannot_delete_self_returns_409()
    {
        using var client = await factory.CreateAdminClientAsync();
        var me = await client.GetFromJsonAsync<JsonElement>(MeUrl, Ct);

        var response = await client.DeleteAsync($"{UsersUrl}/{me.GetProperty("id").GetGuid()}", Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Null(response.Headers.Location);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal("You cannot delete your own account.", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Delete_unknown_admin_returns_404()
    {
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.DeleteAsync($"{UsersUrl}/{Guid.NewGuid()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Admin_can_delete_another_admin()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var id = await CreateAdminAsync(admin, $"other-{Guid.NewGuid():N}", "a-long-password");

        var response = await admin.DeleteAsync($"{UsersUrl}/{id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Deleted_admins_cookie_returns_401()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var username = $"gone-{Guid.NewGuid():N}";
        var id = await CreateAdminAsync(admin, username, "a-long-password");
        using var doomed = await LoginAsync(username, "a-long-password");
        Assert.Equal(HttpStatusCode.OK, (await doomed.GetAsync(MeUrl, Ct)).StatusCode);

        await admin.DeleteAsync($"{UsersUrl}/{id}", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, (await doomed.GetAsync(MeUrl, Ct)).StatusCode);
    }

    [Fact]
    public async Task Setting_password_invalidates_old_cookie()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var username = $"setpw-{Guid.NewGuid():N}";
        var id = await CreateAdminAsync(admin, username, "a-long-password");
        using var other = await LoginAsync(username, "a-long-password");
        // The check compares whole seconds, so the old token must be issued in an earlier second.
        await Task.Delay(TimeSpan.FromSeconds(1.1), Ct);

        var response = await admin.PutAsJsonAsync($"{UsersUrl}/{id}/password", new { password = NewPassword }, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync(MeUrl, Ct)).StatusCode);
        using var relogin = await LoginAsync(username, NewPassword);
        Assert.Equal(HttpStatusCode.OK, (await relogin.GetAsync(MeUrl, Ct)).StatusCode);
    }

    [Fact]
    public async Task Setting_password_for_unknown_admin_returns_404()
    {
        using var admin = await factory.CreateAdminClientAsync();

        var response = await admin.PutAsJsonAsync($"{UsersUrl}/{Guid.NewGuid()}/password", new { password = NewPassword }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Changing_own_password_keeps_caller_signed_in_and_old_password_fails_login()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var username = $"change-{Guid.NewGuid():N}";
        await CreateAdminAsync(admin, username, "a-long-password");
        using var self = await LoginAsync(username, "a-long-password");
        using var staleSession = await LoginAsync(username, "a-long-password");
        await Task.Delay(TimeSpan.FromSeconds(1.1), Ct);

        var response = await self.PutAsJsonAsync(
            "api/v1/admin/auth/password", new { currentPassword = "a-long-password", newPassword = NewPassword }, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains("bs_admin=", Assert.Single(response.Headers.GetValues("Set-Cookie")));
        Assert.Equal(HttpStatusCode.OK, (await self.GetAsync(MeUrl, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await staleSession.GetAsync(MeUrl, Ct)).StatusCode);
        using var oldLogin = NewClient();
        var old = await oldLogin.PostAsJsonAsync(LoginUrl, new { username, password = "a-long-password" }, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, old.StatusCode);
        using var newLogin = await LoginAsync(username, NewPassword);
        Assert.Equal(HttpStatusCode.OK, (await newLogin.GetAsync(MeUrl, Ct)).StatusCode);
    }

    [Fact]
    public async Task Wrong_current_password_returns_400_with_currentPassword_key()
    {
        using var admin = await factory.CreateAdminClientAsync();
        var username = $"wrong-{Guid.NewGuid():N}";
        await CreateAdminAsync(admin, username, "a-long-password");
        using var self = await LoginAsync(username, "a-long-password");

        var response = await self.PutAsJsonAsync(
            "api/v1/admin/auth/password", new { currentPassword = "not-the-password", newPassword = NewPassword }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(response.Headers.Location);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal("Current password is incorrect.", body.GetProperty("errors").GetProperty("currentPassword")[0].GetString());
        Assert.Equal(HttpStatusCode.OK, (await self.GetAsync(MeUrl, Ct)).StatusCode);
    }

    [Fact]
    public async Task Two_admins_deleting_each_other_concurrently_never_leave_zero_admins()
    {
        using var seeded = await factory.CreateAdminClientAsync();
        var seededId = (await seeded.GetFromJsonAsync<JsonElement>(MeUrl, Ct)).GetProperty("id").GetGuid();
        var users = await seeded.GetFromJsonAsync<JsonElement>(UsersUrl, Ct);
        foreach (var other in users.EnumerateArray().Select(u => u.GetProperty("id").GetGuid()).Where(id => id != seededId))
        {
            Assert.Equal(HttpStatusCode.NoContent, (await seeded.DeleteAsync($"{UsersUrl}/{other}", Ct)).StatusCode);
        }

        // Exactly two admins now: the seeded one (A) and B.
        var usernameB = $"cross-{Guid.NewGuid():N}";
        var idB = await CreateAdminAsync(seeded, usernameB, "a-long-password");
        using var clientB = await LoginAsync(usernameB, "a-long-password");

        var aDeletesB = seeded.DeleteAsync($"{UsersUrl}/{idB}", Ct);
        var bDeletesA = clientB.DeleteAsync($"{UsersUrl}/{seededId}", Ct);
        var results = await Task.WhenAll(aDeletesB, bDeletesA);

        // Exactly one delete wins (204). The loser runs after the winner's commit, because the command locks the table:
        //  - A won: B's request gets 409 (last admin), or 401 when B's session was checked after A's commit.
        //  - B won: A's request gets 404 (its target B is gone), or 401 when A's session was checked after B's commit.
        // Both 204 (zero admins left) is the bug the lock prevents.
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.NoContent);
        var loser = results.Single(r => r.StatusCode != HttpStatusCode.NoContent);
        var acceptable = new[] { HttpStatusCode.Conflict, HttpStatusCode.NotFound, HttpStatusCode.Unauthorized };
        Assert.Contains(loser.StatusCode, acceptable);

        var survivor = results[0].StatusCode == HttpStatusCode.NoContent ? seeded : clientB;
        var remaining = await survivor.GetFromJsonAsync<JsonElement>(UsersUrl, Ct);
        Assert.True(remaining.GetArrayLength() >= 1);

        // Restore the seeded admin when it lost, so the other tests in this class can still sign in.
        if (survivor == clientB)
        {
            await CreateAdminAsync(clientB, "admin", "admin-test-password");
        }
    }
}

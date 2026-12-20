using BestSecret.Api.IntegrationTests.Infrastructure;
using Npgsql;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class FirstAdminTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private async Task<List<(string Username, string Hash)>> AdminRowsAsync()
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("SELECT username, password_hash FROM admin_users", connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

        var rows = new List<(string, string)>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            rows.Add((reader.GetString(0), reader.GetString(1)));
        }

        return rows;
    }

    [Fact]
    public async Task First_admin_is_created_from_configuration()
    {
        using var client = factory.CreateClient();

        var rows = await AdminRowsAsync();

        var row = Assert.Single(rows);
        Assert.Equal("admin", row.Username);
        Assert.NotEqual("admin-test-password", row.Hash);
    }

    [Fact]
    public async Task Restart_does_not_create_a_second_admin()
    {
        using var first = factory.CreateClient();
        using var restarted = factory.WithWebHostBuilder(_ => { }).CreateClient();

        Assert.Single(await AdminRowsAsync());
    }
}

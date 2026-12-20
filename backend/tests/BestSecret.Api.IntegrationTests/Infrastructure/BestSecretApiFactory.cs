using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace BestSecret.Api.IntegrationTests.Infrastructure;

/// <summary>Hosts the API against a fresh database on the shared Postgres container.</summary>
public sealed class BestSecretApiFactory(PostgresContainerFixture postgres)
    : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _databaseName = $"t_{Guid.NewGuid():N}";

    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        await using (var admin = new NpgsqlConnection(postgres.AdminConnectionString))
        {
            await admin.OpenAsync();
            await using var command = admin.CreateCommand();
            command.CommandText = $"CREATE DATABASE \"{_databaseName}\"";
            await command.ExecuteNonQueryAsync();
        }

        ConnectionString = new NpgsqlConnectionStringBuilder(postgres.AdminConnectionString)
        {
            Database = _databaseName,
            Pooling = false
        }.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // In-memory config is added after appsettings*.json, so it wins over their values.
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
        [
            new("Database:ConnectionString", ConnectionString),
            new("Site:BaseUrl", "https://bestsecret.test")
        ]));
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await base.DisposeAsync();
    }
}

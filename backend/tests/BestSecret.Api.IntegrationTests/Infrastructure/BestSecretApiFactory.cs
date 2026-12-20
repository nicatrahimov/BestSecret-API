using System.Net;
using System.Net.Http.Json;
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
    private readonly string _imagesPath = Path.Combine(Path.GetTempPath(), $"bestsecret-images-{Guid.NewGuid():N}");

    private readonly SemaphoreSlim _seedLock = new(1, 1);
    private bool _seeded;

    public string ConnectionString { get; private set; } = string.Empty;

    public string ImagesPath => _imagesPath;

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

    /// <summary>Runs <paramref name="seed"/> once per factory (one database), however many tests ask.</summary>
    public async Task EnsureSeededAsync(Func<Task> seed)
    {
        await _seedLock.WaitAsync(TestContext.Current.CancellationToken);
        try
        {
            if (_seeded)
            {
                return;
            }

            await seed();
            _seeded = true;
        }
        finally
        {
            _seedLock.Release();
        }
    }

    /// <summary>A client on https (so the Secure cookie is kept) that is already signed in as the seeded admin.</summary>
    public async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var response = await client.PostAsJsonAsync(
            "api/v1/admin/auth/login",
            new { username = "admin", password = "admin-test-password" },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // In-memory config is added after appsettings*.json, so it wins over their values.
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
        [
            new("Database:ConnectionString", ConnectionString),
            new("Site:BaseUrl", "https://bestsecret.test"),
            new("Admin:Username", "admin"),
            new("Admin:Password", "admin-test-password"),
            new("Admin:LoginAttemptsPerMinute", "1000"),
            new("Jwt:SigningKey", "test-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz-ABCDEFGHI"),
            new("Storage:ImagesPath", _imagesPath)
        ]));
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        _seedLock.Dispose();
        if (Directory.Exists(_imagesPath))
        {
            Directory.Delete(_imagesPath, true);
        }

        await base.DisposeAsync();
    }
}

using Testcontainers.PostgreSql;

namespace BestSecret.Api.IntegrationTests.Infrastructure;

/// <summary>One Postgres container for the whole test run (xUnit v3 assembly fixture).</summary>
public sealed class PostgresContainerFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public string AdminConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}

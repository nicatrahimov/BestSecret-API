using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.DevSeed;
using BestSecret.Api.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BestSecret.Api.IntegrationTests;

public sealed class DevSeedTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    // The POC has 25 products, all active.
    private const int PocProductCount = 25;
    private const int PocActiveProductCount = 25;

    private async Task<long> CountAsync(string table)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);

        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private async Task<JsonElement> GetAsync(HttpClient client, string url) =>
        await client.GetFromJsonAsync<JsonElement>(url, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Seed_creates_poc_catalog_once()
    {
        using var client = factory.CreateClient(); // starts the host and applies migrations
        var seeder = new DevCatalogSeeder(factory.Services.GetRequiredService<IServiceScopeFactory>());

        await seeder.SeedAsync(TestContext.Current.CancellationToken);
        await seeder.SeedAsync(TestContext.Current.CancellationToken);

        Assert.Equal(PocProductCount, await CountAsync("products"));
        Assert.Equal(10, await CountAsync("categories"));

        var all = await GetAsync(client, "api/v1/products?pageSize=60");
        Assert.Equal(PocActiveProductCount, all.GetProperty("totalCount").GetInt32());

        var found = await GetAsync(client, "api/v1/products?q=03");
        Assert.Equal(1, found.GetProperty("totalCount").GetInt32());
        var item = found.GetProperty("items")[0];
        Assert.Equal("Best Secret Beauty", item.GetProperty("brand").GetString());
        Assert.Equal("Liquid Foundation", item.GetProperty("nameEn").GetString());
    }
}

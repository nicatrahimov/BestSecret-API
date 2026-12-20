using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using Npgsql;

namespace BestSecret.Api.IntegrationTests.Store;

public sealed class StoreTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    [Fact]
    public async Task Settings_return_seeded_whatsapp_number()
    {
        using var client = factory.CreateClient();

        var json = await client.GetFromJsonAsync<JsonElement>("api/v1/settings", TestContext.Current.CancellationToken);

        Assert.Equal("994703408434", json.GetProperty("whatsappNumber").GetString());
        Assert.Equal("AZN", json.GetProperty("currencyCode").GetString());
    }

    [Fact]
    public async Task Banners_return_only_active_with_image_in_order()
    {
        using var client = factory.CreateClient();
        await InsertBannerAsync("Second", 20, true, "banners/second.jpg");
        await InsertBannerAsync("First", 10, true, "banners/first.jpg");
        await InsertBannerAsync("Inactive", 5, false, "banners/inactive.jpg");
        await InsertBannerAsync("NoImage", 1, true, null);

        var json = await client.GetFromJsonAsync<JsonElement>("api/v1/banners", TestContext.Current.CancellationToken);

        var titles = json.EnumerateArray().Select(b => b.GetProperty("titleAz").GetString()).ToList();
        Assert.Equal(["First", "Second"], titles);
        Assert.Equal("banners/first.jpg", json[0].GetProperty("imageKey").GetString());
    }

    private async Task InsertBannerAsync(string title, int sortOrder, bool active, string? imageKey)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "INSERT INTO banners (id, sort_order, is_active, title_az, image_key) VALUES ($1, $2, $3, $4, $5)", connection)
        {
            Parameters =
            {
                new() { Value = Guid.CreateVersion7() },
                new() { Value = sortOrder },
                new() { Value = active },
                new() { Value = title },
                new() { Value = (object?)imageKey ?? DBNull.Value },
            },
        };
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}

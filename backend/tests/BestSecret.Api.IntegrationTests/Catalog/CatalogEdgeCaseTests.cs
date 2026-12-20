using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using Npgsql;

namespace BestSecret.Api.IntegrationTests.Catalog;

public sealed class CatalogEdgeCaseTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private async Task<JsonElement> GetJsonAsync(string url)
    {
        _ = factory.Services;
        using var client = factory.CreateClient();

        return await client.GetFromJsonAsync<JsonElement>(url, TestContext.Current.CancellationToken);
    }

    private async Task ExecuteSqlAsync(string sql, Guid id)
    {
        _ = factory.Services;
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("loccitane")]
    [InlineData("L'Occitane")]
    [InlineData("L’Occitane")]
    public async Task Search_finds_brand_with_apostrophe(string q)
    {
        var catalog = new TestCatalog(factory);
        var category = await catalog.CategoryAsync("Apostrophe " + Guid.NewGuid().ToString("N"));
        await catalog.ProductAsync("L’Occitane", "Shea Butter", category);

        var page = await GetJsonAsync($"api/v1/products?q={Uri.EscapeDataString(q)}");

        // The theory cases share one database, so each run adds a product; every match must be the L’Occitane brand.
        var brands = page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("brand").GetString()).ToList();
        Assert.NotEmpty(brands);
        Assert.All(brands, b => Assert.Equal("L’Occitane", b));
    }

    [Fact]
    public async Task Search_finds_accented_brand_without_accent()
    {
        var catalog = new TestCatalog(factory);
        var category = await catalog.CategoryAsync("Accent " + Guid.NewGuid().ToString("N"));
        await catalog.ProductAsync("Parfums de Marly", "Althaïr", category);

        var page = await GetJsonAsync("api/v1/products?q=althair");

        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Subcategory_of_inactive_parent_is_hidden()
    {
        var catalog = new TestCatalog(factory);
        var parent = await catalog.CategoryAsync("Hidden parent", active: false);
        var child = await catalog.CategoryAsync("Orphan child", parent);
        await catalog.ProductAsync("ChildBrand", "Thing", child);

        var page = await GetJsonAsync("api/v1/products?category=orphan-child");
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());

        var all = await GetJsonAsync("api/v1/products?q=childbrand");
        var slug = all.GetProperty("items")[0].GetProperty("slugEn").GetString();
        var detail = await GetJsonAsync($"api/v1/products/by-slug/{slug}");
        Assert.Equal(0, detail.GetProperty("categories").GetArrayLength());
    }

    [Fact]
    public async Task Product_without_variants_is_in_neither_count_nor_items()
    {
        var catalog = new TestCatalog(factory);
        var category = await catalog.CategoryAsync("Novariants " + Guid.NewGuid().ToString("N"));
        var id = await catalog.ProductAsync("NoVariantBrand", "Empty", category);
        await ExecuteSqlAsync("DELETE FROM product_variants WHERE product_id = @id", id);

        var page = await GetJsonAsync("api/v1/products?q=novariantbrand");

        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, page.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Unknown_route_returns_problem_details()
    {
        _ = factory.Services;
        using var client = factory.CreateClient();

        var response = await client.GetAsync("api/v1/does-not-exist", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}

using System.Collections.Immutable;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using BestSecret.Products.Models;
using Npgsql;

namespace BestSecret.Api.IntegrationTests.Catalog;

public sealed class ProductDetailTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private async Task<Guid> SaveAsync(
        string brand, string nameAz, string nameEn, string slugAz, string slugEn, bool active, params SaveVariantModel[] variants)
    {
        var catalog = new TestCatalog(factory);
        var categoryId = await catalog.CategoryAsync("Detail " + slugEn);
        var audienceId = await catalog.AudienceIdAsync("men");
        var model = new SaveProductModel(
            brand, nameAz, nameEn, slugAz, slugEn, "Təsvir", "Description", active, true, false, true, 0, null,
            [categoryId], [audienceId], [.. variants]);

        return await catalog.SaveProductAsync(null, model);
    }

    private SaveVariantModel Variant(string volume, decimal price, decimal? sale, bool isDefault) =>
        new(null, volume, null, null, null, null, price, sale, true, isDefault);

    private async Task<HttpResponseMessage> GetAsync(string slug)
    {
        _ = factory.Services;
        using var client = factory.CreateClient();

        return await client.GetAsync($"api/v1/products/by-slug/{slug}", TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Finds_product_by_az_slug_and_by_en_slug()
    {
        var id = await SaveAsync("Dior", "Savaj", "Sauvage", "savaj-az", "sauvage-en", true, Variant("100 ml", 100, null, true));

        var byAz = await (await GetAsync("savaj-az")).Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var byEn = await (await GetAsync("sauvage-en")).Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal(id, byAz.GetProperty("id").GetGuid());
        Assert.Equal(id, byEn.GetProperty("id").GetGuid());
        Assert.Equal("Dior", byAz.GetProperty("brand").GetString());
        Assert.Equal(1, byAz.GetProperty("categories").GetArrayLength());
        Assert.Equal("men", byAz.GetProperty("audienceCodes")[0].GetString());
    }

    [Fact]
    public async Task Slug_lookup_is_case_insensitive()
    {
        await SaveAsync("Dior", "Sauvage AZ", "Sauvage", "sauvage", "sauvage-eau", true, Variant("100 ml", 100, null, true));

        Assert.Equal(HttpStatusCode.OK, (await GetAsync("SAUVAGE")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("Sauvage-EAU")).StatusCode);
    }

    [Fact]
    public async Task Inactive_product_returns_404()
    {
        await SaveAsync("Draft", "Qaralama", "Draft", "qaralama", "draft-en", false, Variant("50 ml", 10, null, true));

        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync("qaralama")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync("draft-en")).StatusCode);
    }

    [Fact]
    public async Task Unknown_slug_returns_404_problem_details()
    {
        var response = await GetAsync("no-such-product");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Detail_excludes_children_of_inactive_categories()
    {
        var catalog = new TestCatalog(factory);
        var parent = await catalog.CategoryAsync("Archived", active: false);
        var child = await catalog.CategoryAsync("Archived child", parent);
        var id = await catalog.ProductAsync("Dior", "Public without a category", child);

        var detail = await (await GetAsync("public-without-a-category")).Content.ReadFromJsonAsync<JsonElement>(
            TestContext.Current.CancellationToken);

        Assert.Equal(id, detail.GetProperty("id").GetGuid());
        Assert.Empty(detail.GetProperty("categories").EnumerateArray());
    }

    [Fact]
    public async Task Detail_contains_ordered_variants_with_discounts()
    {
        var id = await SaveAsync(
            "Chanel", "Koko", "Coco", "koko-detail", "coco-detail", true,
            Variant("30 ml", 100, 75, true), Variant("50 ml", 160, null, false), Variant("100 ml", 200, 100, false));

        await using (var connection = new NpgsqlConnection(factory.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var orderVariants = new NpgsqlCommand("""
                UPDATE product_variants
                SET sort_order = CASE volume WHEN '100 ml' THEN 0 WHEN '30 ml' THEN 1 ELSE 2 END
                WHERE product_id = @p
                """, connection);
            orderVariants.Parameters.AddWithValue("p", id);
            await orderVariants.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
            foreach (var (key, order) in new[] { ("b.jpg", 2), ("a.jpg", 1) })
            {
                await using var command = new NpgsqlCommand(
                    "INSERT INTO product_images (id, product_id, sort_order, file_key, width, height) VALUES (@id, @p, @o, @k, 800, 600)",
                    connection);
                command.Parameters.AddWithValue("id", Guid.CreateVersion7());
                command.Parameters.AddWithValue("p", id);
                command.Parameters.AddWithValue("o", order);
                command.Parameters.AddWithValue("k", key);
                await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
            }
        }

        var detail = await (await GetAsync("coco-detail")).Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        var variants = detail.GetProperty("variants").EnumerateArray().ToList();
        Assert.Equal(["100 ml", "30 ml", "50 ml"], variants.Select(v => v.GetProperty("volume").GetString()));
        Assert.Equal([50, 25, 0], variants.Select(v => v.GetProperty("discountPercent").GetInt32()));
        Assert.Equal(
            ["a.jpg", "b.jpg"],
            detail.GetProperty("images").EnumerateArray().Select(i => i.GetProperty("fileKey").GetString()));
    }
}

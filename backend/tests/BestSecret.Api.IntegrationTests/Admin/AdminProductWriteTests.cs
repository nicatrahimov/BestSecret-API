using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AdminProductWriteTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private const string ProductsUrl = "api/v1/admin/products";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private object Variant(string volume = "50 ml", decimal price = 100m, decimal? salePrice = null, string? colorHex = null,
        Guid? id = null, bool isDefault = false) =>
        new { id, volume, colorAz = "Qırmızı", colorEn = "Red", colorCode = "R1", colorHex, price, salePrice, inStock = true, isDefault };

    private object Body(
        string brand, string nameAz = "Ad", string nameEn = "Name", bool isActive = true,
        Guid[]? categoryIds = null, Guid[]? audienceIds = null, object[]? variants = null,
        string? slugAz = null, string? slugEn = null) =>
        new
        {
            brand, nameAz, nameEn, slugAz, slugEn,
            descriptionAz = "desc az", descriptionEn = "desc en",
            isActive, isFeatured = true, isBestSeller = false, isNew = true, sortOrder = 5, externalRef = (string?)null,
            categoryIds = categoryIds ?? [], audienceIds = audienceIds ?? [],
            variants = variants ?? [Variant()]
        };

    private async Task<(Guid Category, Guid Audience)> LinksAsync(string categoryName)
    {
        var catalog = new TestCatalog(factory);

        return (await catalog.CategoryAsync(categoryName), await catalog.AudienceIdAsync("women"));
    }

    private async Task<Guid> CreateAsync(HttpClient client, object body)
    {
        var response = await client.PostAsJsonAsync(ProductsUrl, body, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement> ErrorsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("errors");
    }

    [Fact]
    public async Task Create_then_get_round_trips_all_fields()
    {
        var (category, audience) = await LinksAsync("Write RoundTrip Cat");
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(ProductsUrl, Body(
            "WriteBrand", categoryIds: [category], audienceIds: [audience],
            variants: [Variant("50 ml", 100m, 80m, "#aabbcc", isDefault: true), Variant("100 ml", 150m)],
            slugAz: "write-round-trip-az", slugEn: "write-round-trip-en"), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
        Assert.Equal($"/{ProductsUrl}/{id}", response.Headers.Location!.OriginalString);
        var json = await client.GetFromJsonAsync<JsonElement>($"{ProductsUrl}/{id}", Ct);
        Assert.Equal(("WriteBrand", "Ad", "Name"), (json.GetProperty("brand").GetString(), json.GetProperty("nameAz").GetString(), json.GetProperty("nameEn").GetString()));
        Assert.Equal(("write-round-trip-az", "write-round-trip-en"), (json.GetProperty("slugAz").GetString(), json.GetProperty("slugEn").GetString()));
        Assert.Equal(("desc az", "desc en"), (json.GetProperty("descriptionAz").GetString(), json.GetProperty("descriptionEn").GetString()));
        Assert.True(json.GetProperty("isActive").GetBoolean());
        Assert.True(json.GetProperty("isFeatured").GetBoolean());
        Assert.False(json.GetProperty("isBestSeller").GetBoolean());
        Assert.True(json.GetProperty("isNew").GetBoolean());
        Assert.Equal(5, json.GetProperty("sortOrder").GetInt32());
        Assert.Equal([category], json.GetProperty("categoryIds").EnumerateArray().Select(e => e.GetGuid()));
        Assert.Equal([audience], json.GetProperty("audienceIds").EnumerateArray().Select(e => e.GetGuid()));
        var variants = json.GetProperty("variants").EnumerateArray().ToList();
        Assert.Equal(["50 ml", "100 ml"], variants.Select(v => v.GetProperty("volume").GetString()));
        Assert.Equal(80m, variants[0].GetProperty("salePrice").GetDecimal());
        Assert.Equal("#aabbcc", variants[0].GetProperty("colorHex").GetString());
        Assert.Equal(150m, variants[1].GetProperty("price").GetDecimal());
        Assert.True(variants[0].GetProperty("isDefault").GetBoolean());
    }

    [Fact]
    public async Task Create_invalid_returns_400_with_field_keys()
    {
        var (_, audience) = await LinksAsync("Write Invalid Cat");
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(ProductsUrl, Body("WriteBrand", audienceIds: [audience]), Ct);

        var errors = await ErrorsAsync(response);
        Assert.True(errors.TryGetProperty("categoryIds", out _));
    }

    [Fact]
    public async Task Bad_variant_hex_returns_400_with_nested_key()
    {
        var (category, audience) = await LinksAsync("Write Hex Cat");
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(ProductsUrl, Body(
            "WriteBrand", categoryIds: [category], audienceIds: [audience], variants: [Variant(colorHex: "red")]), Ct);

        var errors = await ErrorsAsync(response);
        Assert.True(errors.TryGetProperty("variants[0].colorHex", out _));
    }

    [Fact]
    public async Task Update_keeps_variant_ids_and_replaces_links()
    {
        var (first, audience) = await LinksAsync("Write Update First");
        var (second, _) = await LinksAsync("Write Update Second");
        using var client = await factory.CreateAdminClientAsync();
        var id = await CreateAsync(client, Body(
            "WriteUpdate", categoryIds: [first], audienceIds: [audience], variants: [Variant("50 ml", isDefault: true)]));
        var before = await client.GetFromJsonAsync<JsonElement>($"{ProductsUrl}/{id}", Ct);
        var variantId = before.GetProperty("variants")[0].GetProperty("id").GetGuid();

        var response = await client.PutAsJsonAsync($"{ProductsUrl}/{id}", Body(
            "WriteUpdate2", nameEn: "Renamed", categoryIds: [second], audienceIds: [audience],
            variants: [Variant("75 ml", 120m, id: variantId, isDefault: true)]), Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await client.GetFromJsonAsync<JsonElement>($"{ProductsUrl}/{id}", Ct);
        Assert.Equal("WriteUpdate2", after.GetProperty("brand").GetString());
        Assert.Equal("Renamed", after.GetProperty("nameEn").GetString());
        Assert.Equal([second], after.GetProperty("categoryIds").EnumerateArray().Select(e => e.GetGuid()));
        var variant = Assert.Single(after.GetProperty("variants").EnumerateArray());
        Assert.Equal(variantId, variant.GetProperty("id").GetGuid());
        Assert.Equal(("75 ml", 120m), (variant.GetProperty("volume").GetString(), variant.GetProperty("price").GetDecimal()));
    }

    [Fact]
    public async Task Update_unknown_returns_404()
    {
        var (category, audience) = await LinksAsync("Write Unknown Cat");
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.PutAsJsonAsync(
            $"{ProductsUrl}/{Guid.NewGuid()}", Body("WriteBrand", categoryIds: [category], audienceIds: [audience]), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Flags_toggle_featured()
    {
        var (category, audience) = await LinksAsync("Write Flags Cat");
        using var client = await factory.CreateAdminClientAsync();
        var id = await CreateAsync(client, Body("WriteFlags", categoryIds: [category], audienceIds: [audience]));

        var off = await client.PatchAsJsonAsync($"{ProductsUrl}/{id}/flags", new { isFeatured = false }, Ct);
        var json = await client.GetFromJsonAsync<JsonElement>($"{ProductsUrl}/{id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, off.StatusCode);
        Assert.False(json.GetProperty("isFeatured").GetBoolean());
        Assert.True(json.GetProperty("isActive").GetBoolean());
        Assert.True(json.GetProperty("isNew").GetBoolean());

        var unknown = await client.PatchAsJsonAsync($"{ProductsUrl}/{Guid.NewGuid()}/flags", new { isFeatured = true }, Ct);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task Activating_incomplete_draft_returns_400()
    {
        using var client = await factory.CreateAdminClientAsync();
        var id = await CreateAsync(client, Body("WriteDraft", nameEn: "", isActive: false));

        var response = await client.PatchAsJsonAsync($"{ProductsUrl}/{id}/flags", new { isActive = true }, Ct);

        var errors = await ErrorsAsync(response);
        Assert.True(errors.TryGetProperty("nameEn", out _));
        Assert.True(errors.TryGetProperty("categoryIds", out _));
        Assert.True(errors.TryGetProperty("audienceIds", out _));
        var json = await client.GetFromJsonAsync<JsonElement>($"{ProductsUrl}/{id}", Ct);
        Assert.False(json.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Delete_removes_product_and_its_image_folder()
    {
        var (category, audience) = await LinksAsync("Write Delete Cat");
        using var client = await factory.CreateAdminClientAsync();
        var id = await CreateAsync(client, Body("WriteDelete", categoryIds: [category], audienceIds: [audience]));
        var folder = Path.Combine(factory.ImagesPath, "products", id.ToString());
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "dummy-400.webp"), "x", Ct);

        var response = await client.DeleteAsync($"{ProductsUrl}/{id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(Directory.Exists(folder));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{ProductsUrl}/{id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{ProductsUrl}/{id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Duplicate_slug_returns_400_slugAz()
    {
        var (category, audience) = await LinksAsync("Write Slug Cat");
        using var client = await factory.CreateAdminClientAsync();
        await CreateAsync(client, Body("WriteSlug", categoryIds: [category], audienceIds: [audience], slugAz: "write-taken-slug", slugEn: "write-taken-slug-en"));

        var response = await client.PostAsJsonAsync(ProductsUrl, Body(
            "WriteSlug2", categoryIds: [category], audienceIds: [audience], slugAz: "write-taken-slug", slugEn: "write-other-slug-en"), Ct);

        var errors = await ErrorsAsync(response);
        Assert.True(errors.TryGetProperty("slugAz", out _));
        Assert.False(errors.TryGetProperty("slugEn", out _));
    }

    [Fact]
    public async Task Cross_language_slug_has_one_winner()
    {
        using var client = await factory.CreateAdminClientAsync();
        var a = Body("Alpha", isActive: false, slugAz: "shared-race", slugEn: "alpha-en");
        var b = Body("Beta", isActive: false, slugAz: "beta-az", slugEn: "shared-race");
        var results = await Task.WhenAll(client.PostAsJsonAsync(ProductsUrl, a, Ct), client.PostAsJsonAsync(ProductsUrl, b, Ct));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Activation_cannot_publish_an_incomplete_draft()
    {
        using var client = await factory.CreateAdminClientAsync();
        var (category, audience) = await LinksAsync("Race activation");
        var id = await CreateAsync(client, Body("Ready", isActive: false, categoryIds: [category], audienceIds: [audience]));
        var url = $"{ProductsUrl}/{id}";
        var results = await Task.WhenAll(
            client.PutAsJsonAsync(url, Body("Incomplete", isActive: false), Ct),
            client.PatchAsJsonAsync($"{url}/flags", new { isActive = true }, Ct));
        Assert.True(results[0].IsSuccessStatusCode);
        Assert.True(results[1].StatusCode is HttpStatusCode.NoContent or HttpStatusCode.BadRequest);
        var product = await client.GetFromJsonAsync<JsonElement>(url, Ct);
        Assert.False(product.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Concurrent_saves_cannot_resurrect_removed_variants()
    {
        using var client = await factory.CreateAdminClientAsync();
        var id = await CreateAsync(client, Body("Ready", isActive: false, variants: [Variant(), Variant("100 ml")]));
        var url = $"{ProductsUrl}/{id}";
        var variants = (await client.GetFromJsonAsync<JsonElement>(url, Ct)).GetProperty("variants");
        var results = await Task.WhenAll(variants.EnumerateArray().Select(v =>
            client.PutAsJsonAsync(url, Body("Edit", isActive: false, variants: [Variant(id: v.GetProperty("id").GetGuid())]), Ct)));
        Assert.Single(results, r => r.IsSuccessStatusCode);
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.BadRequest);
        var product = await client.GetFromJsonAsync<JsonElement>(url, Ct);
        Assert.Single(product.GetProperty("variants").EnumerateArray());
    }
}

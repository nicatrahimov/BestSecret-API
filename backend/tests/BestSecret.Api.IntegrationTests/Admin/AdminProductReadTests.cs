using System.Collections.Immutable;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using BestSecret.Products.Models;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AdminProductReadTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private const string ProductsUrl = "api/v1/admin/products";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<JsonElement> GetAsync(string url)
    {
        using var client = await factory.CreateAdminClientAsync();

        return await client.GetFromJsonAsync<JsonElement>(url, Ct);
    }

    private async Task<List<Guid>> ListIdsAsync(string query)
    {
        var json = await GetAsync($"{ProductsUrl}?pageSize=100&{query}");

        return json.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).ToList();
    }

    private async Task<Guid> DraftAsync(TestCatalog catalog, string brand, string nameEn)
    {
        var model = new SaveProductModel(
            brand, string.Empty, nameEn, null, null, null, null, false, false, false, false, 0, null,
            [], [], [new SaveVariantModel(null, null, null, null, null, null, 10m, null, true, true)]);

        return await catalog.SaveProductAsync(null, model);
    }

    [Fact]
    public async Task List_includes_inactive_products()
    {
        var catalog = new TestCatalog(factory);
        var category = await catalog.CategoryAsync("List Inactive Cat");
        var active = await catalog.ProductAsync("ListBrand", "List Active", category);
        var inactive = await catalog.ProductAsync("ListBrand", "List Inactive", category, active: false);

        var json = await GetAsync($"{ProductsUrl}?q=listbrand");

        var items = json.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, json.GetProperty("totalCount").GetInt32());
        Assert.Equal((1, 25), (json.GetProperty("page").GetInt32(), json.GetProperty("pageSize").GetInt32()));
        Assert.Equal(
            new[] { active, inactive }.Order(),
            items.Select(i => i.GetProperty("id").GetGuid()).Order());
        var inactiveItem = items.Single(i => i.GetProperty("id").GetGuid() == inactive);
        Assert.False(inactiveItem.GetProperty("isActive").GetBoolean());
        Assert.False(inactiveItem.GetProperty("needsAttention").GetBoolean());
        Assert.Equal(100m, inactiveItem.GetProperty("price").GetDecimal());
        Assert.Equal(1, inactiveItem.GetProperty("variantCount").GetInt32());
        Assert.True(inactiveItem.GetProperty("inStock").GetBoolean());
    }

    [Fact]
    public async Task Needs_attention_filter_returns_only_incomplete_inactive_products()
    {
        var catalog = new TestCatalog(factory);
        var category = await catalog.CategoryAsync("Attention Cat");
        var complete = await catalog.ProductAsync("AttnBrand", "Attn Complete", category);
        var completeInactive = await catalog.ProductAsync("AttnBrand", "Attn Complete Off", category, active: false);
        var draft = await DraftAsync(catalog, "AttnBrand", "Attn Draft");

        var needsAttention = await ListIdsAsync("q=attnbrand&status=needsAttention");
        var inactive = await ListIdsAsync("q=attnbrand&status=inactive");
        var active = await ListIdsAsync("q=attnbrand&status=active");

        Assert.Equal([draft], needsAttention);
        Assert.Equal(new[] { completeInactive, draft }.Order(), inactive.Order());
        Assert.Equal([complete], active);
    }

    [Fact]
    public async Task Search_finds_by_brand_and_name()
    {
        var catalog = new TestCatalog(factory);
        var category = await catalog.CategoryAsync("Search Cat");
        var product = await catalog.ProductAsync("Zanzibar", "Midnight Orchid", category);
        await catalog.ProductAsync("Other House", "Plain Water", category);

        Assert.Equal([product], await ListIdsAsync("q=zanzibar"));
        Assert.Equal([product], await ListIdsAsync("q=orchid"));
        Assert.Equal([product], await ListIdsAsync("q=ZANZIBAR%20midnight"));
        Assert.Empty(await ListIdsAsync("q=zanzibar%20water"));
    }

    [Fact]
    public async Task Category_filter_includes_subcategories()
    {
        var catalog = new TestCatalog(factory);
        var parent = await catalog.CategoryAsync("Filter Parent");
        var child = await catalog.CategoryAsync("Filter Child", parent);
        var other = await catalog.CategoryAsync("Filter Other");
        var inParent = await catalog.ProductAsync("CatBrand", "In parent", parent);
        var inChild = await catalog.ProductAsync("CatBrand", "In child", child);
        var inOther = await catalog.ProductAsync("CatBrand", "In other", other, "men");

        Assert.Equal(new[] { inParent, inChild }.Order(), (await ListIdsAsync($"categoryId={parent}")).Order());
        Assert.Equal([inChild], await ListIdsAsync($"categoryId={child}"));
        Assert.Equal([inOther], await ListIdsAsync($"categoryId={other}"));
        Assert.Equal([inOther], await ListIdsAsync($"categoryId={other}&audience=men"));
        Assert.Empty(await ListIdsAsync($"categoryId={parent}&audience=men"));
    }

    [Fact]
    public async Task Get_returns_full_editor_model_with_ids()
    {
        var catalog = new TestCatalog(factory);
        var first = await catalog.CategoryAsync("Editor First");
        var second = await catalog.CategoryAsync("Editor Second");
        var women = await catalog.AudienceIdAsync("women");
        var kids = await catalog.AudienceIdAsync("kids");
        var model = new SaveProductModel(
            "EditorBrand", "Ad", "Name", null, null, "desc az", "desc en", false, true, false, true, 3, "ext-9",
            [first, second], [women, kids],
            [
                new SaveVariantModel(null, "50 ml", null, null, null, null, 50m, null, true, true),
                new SaveVariantModel(null, "100 ml", null, null, null, null, 90m, 80m, false, false)
            ]);
        var id = await catalog.SaveProductAsync(null, model);

        var json = await GetAsync($"{ProductsUrl}/{id}");

        Assert.Equal(id, json.GetProperty("id").GetGuid());
        Assert.Equal(("EditorBrand", "Ad", "Name"), (json.GetProperty("brand").GetString(), json.GetProperty("nameAz").GetString(), json.GetProperty("nameEn").GetString()));
        Assert.Equal(("desc az", "desc en", "ext-9"), (json.GetProperty("descriptionAz").GetString(), json.GetProperty("descriptionEn").GetString(), json.GetProperty("externalRef").GetString()));
        Assert.False(json.GetProperty("isActive").GetBoolean());
        Assert.True(json.GetProperty("isFeatured").GetBoolean());
        Assert.Equal(3, json.GetProperty("sortOrder").GetInt32());
        Assert.Equal(new[] { first, second }.Order(), json.GetProperty("categoryIds").EnumerateArray().Select(e => e.GetGuid()).Order());
        Assert.Equal(new[] { women, kids }.Order(), json.GetProperty("audienceIds").EnumerateArray().Select(e => e.GetGuid()).Order());
        var variants = json.GetProperty("variants").EnumerateArray().ToList();
        Assert.Equal(["50 ml", "100 ml"], variants.Select(v => v.GetProperty("volume").GetString()));
        Assert.Equal(11, variants[1].GetProperty("discountPercent").GetInt32());
        Assert.Equal(80m, variants[1].GetProperty("salePrice").GetDecimal());
        Assert.Empty(json.GetProperty("images").EnumerateArray());
    }

    [Fact]
    public async Task Get_unknown_returns_404()
    {
        using var client = await factory.CreateAdminClientAsync();

        var response = await client.GetAsync($"{ProductsUrl}/{Guid.NewGuid()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

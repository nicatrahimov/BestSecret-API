using System.Collections.Immutable;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using BestSecret.Products.Models;

namespace BestSecret.Api.IntegrationTests.Catalog;

public sealed class AudiencesAndCategoriesTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private async Task<JsonElement> GetAsync(string url)
    {
        using var client = factory.CreateClient();

        return await client.GetFromJsonAsync<JsonElement>(url, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Audiences_return_three_with_active_product_counts()
    {
        var before = CountsByCode(await GetAsync("api/v1/audiences"));
        var catalog = new TestCatalog(factory);
        var category = await catalog.CategoryAsync("Audience Perfume");
        await catalog.ProductAsync("Brand", "Active one", category);
        await catalog.ProductAsync("Brand", "Active two", category);
        await catalog.ProductAsync("Brand", "Hidden", category, active: false);

        var json = await GetAsync("api/v1/audiences");

        var codes = json.EnumerateArray().Select(a => a.GetProperty("code").GetString()).ToList();
        Assert.Equal(["men", "women", "kids"], codes);
        var counts = CountsByCode(json);
        Assert.Equal(2, counts["women"] - before["women"]);
        Assert.Equal(0, counts["men"] - before["men"]);
        Assert.Equal(0, counts["kids"] - before["kids"]);
    }

    [Fact]
    public async Task Category_tree_nests_children_and_counts_distinct_products()
    {
        var catalog = new TestCatalog(factory);
        var makeup = await catalog.CategoryAsync("Makeup Tree");
        var lips = await catalog.CategoryAsync("Lips Tree", makeup);
        var productA = await catalog.ProductAsync("Brand", "Lipstick A", lips);
        await catalog.ProductAsync("Brand", "Lipstick B", lips);
        await LinkAsync(productA, makeup, lips);

        var json = await GetAsync("api/v1/categories");

        var root = json.EnumerateArray().Single(c => c.GetProperty("nameEn").GetString() == "Makeup Tree");
        Assert.Equal(2, root.GetProperty("productCount").GetInt32());
        var child = root.GetProperty("children").EnumerateArray().Single();
        Assert.Equal("Lips Tree", child.GetProperty("nameEn").GetString());
        Assert.Equal(2, child.GetProperty("productCount").GetInt32());
        Assert.Empty(child.GetProperty("children").EnumerateArray());
    }

    [Fact]
    public async Task Inactive_category_and_its_children_are_hidden()
    {
        var catalog = new TestCatalog(factory);
        var hidden = await catalog.CategoryAsync("Hidden Root", active: false);
        await catalog.CategoryAsync("Hidden Child", hidden);
        var visible = await catalog.CategoryAsync("Visible Root");
        await catalog.CategoryAsync("Hidden Leaf", visible, active: false);

        var json = await GetAsync("api/v1/categories");

        var names = json.EnumerateArray().Select(c => c.GetProperty("nameEn").GetString()).ToList();
        Assert.DoesNotContain("Hidden Root", names);
        Assert.DoesNotContain("Hidden Child", names);
        var root = json.EnumerateArray().Single(c => c.GetProperty("nameEn").GetString() == "Visible Root");
        Assert.Empty(root.GetProperty("children").EnumerateArray());
    }

    [Fact]
    public async Task Category_tree_respects_sibling_order_before_name()
    {
        var catalog = new TestCatalog(factory);
        var parent = await catalog.CategoryAsync("Sibling order");
        await catalog.CategoryAsync("Zebra first", parent);
        await catalog.CategoryAsync("Apple second", parent);

        var tree = await GetAsync("api/v1/categories");
        var siblings = tree.EnumerateArray().Single(node => node.GetProperty("id").GetGuid() == parent).GetProperty("children");

        Assert.Equal(["Zebra first", "Apple second"], siblings.EnumerateArray().Select(node => node.GetProperty("nameEn").GetString()));
    }

    private Dictionary<string, int> CountsByCode(JsonElement json) =>
        json.EnumerateArray().ToDictionary(a => a.GetProperty("code").GetString()!, a => a.GetProperty("productCount").GetInt32());

    private async Task LinkAsync(Guid productId, params Guid[] categoryIds)
    {
        var catalog = new TestCatalog(factory);
        var audienceId = await catalog.AudienceIdAsync("women");
        var variants = ImmutableList.Create(new SaveVariantModel(null, "100 ml", null, null, null, null, 100, null, true, true));
        var model = new SaveProductModel(
            "Brand", "Lipstick A", "Lipstick A", null, null, null, null, true, false, false, false, 0, null,
            categoryIds.ToImmutableList(), [audienceId], variants);
        await catalog.SaveProductAsync(productId, model);
    }
}

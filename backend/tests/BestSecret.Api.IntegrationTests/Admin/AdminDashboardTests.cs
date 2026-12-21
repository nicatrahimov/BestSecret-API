using System.Collections.Immutable;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using BestSecret.Products.Models;

namespace BestSecret.Api.IntegrationTests.Admin;

public sealed class AdminDashboardTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    [Fact]
    public async Task Counts_match_seeded_catalog()
    {
        var catalog = new TestCatalog(factory);
        var perfume = await catalog.CategoryAsync("Dash Perfume");
        var floral = await catalog.CategoryAsync("Dash Floral", perfume);
        var makeup = await catalog.CategoryAsync("Dash Makeup");
        var women = await catalog.AudienceIdAsync("women");

        // Discounted, featured, in the child category.
        await catalog.SaveProductAsync(null, Save("Dash A", floral, women, active: true, featured: true, 100m, 80m, inStock: true));
        // Inactive, in the other top-level category.
        await catalog.ProductAsync("Dash", "Dash B", makeup, active: false);
        // Out of stock, linked to both the parent and the child (counted once for the parent).
        await catalog.SaveProductAsync(null, Save("Dash C", perfume, women, active: true, featured: false, 50m, null, inStock: false, floral));

        using var client = await factory.CreateAdminClientAsync();
        var json = await client.GetFromJsonAsync<JsonElement>("api/v1/admin/dashboard", TestContext.Current.CancellationToken);

        Assert.Equal(3, json.GetProperty("products").GetInt32());
        Assert.Equal(2, json.GetProperty("activeProducts").GetInt32());
        Assert.Equal(1, json.GetProperty("discountedProducts").GetInt32());
        Assert.Equal(1, json.GetProperty("featuredProducts").GetInt32());
        Assert.Equal(1, json.GetProperty("outOfStockProducts").GetInt32());
        Assert.Equal(3, json.GetProperty("categories").GetInt32());
        var perCategory = json.GetProperty("productsPerCategory").EnumerateArray().ToList();
        Assert.Equal(["Dash Perfume", "Dash Makeup"], perCategory.Select(c => c.GetProperty("nameEn").GetString()));
        Assert.Equal([2, 1], perCategory.Select(c => c.GetProperty("productCount").GetInt32()));
        Assert.Equal(perfume, perCategory[0].GetProperty("id").GetGuid());
    }

    private SaveProductModel Save(
        string name, Guid categoryId, Guid audienceId, bool active, bool featured, decimal price, decimal? sale, bool inStock,
        params Guid[] extraCategories) =>
        new("Dash", name, name, null, null, null, null, active, featured, false, false, 0, null,
            [categoryId, .. extraCategories], [audienceId],
            [new SaveVariantModel(null, "100 ml", null, null, null, null, price, sale, inStock, true)]);
}

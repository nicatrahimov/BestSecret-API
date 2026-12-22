using System.Collections.Immutable;
using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using BestSecret.Categories.Commands;
using BestSecret.Categories.Models;
using BestSecret.Products.Models;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Api.IntegrationTests.Catalog;

public sealed class CatalogTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private async Task<JsonElement> GetAsync(string query = "")
    {
        await SeedAsync();
        using var client = factory.CreateClient();

        return await client.GetFromJsonAsync<JsonElement>($"api/v1/products{query}", TestContext.Current.CancellationToken);
    }

    private List<string> Brands(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("brand").GetString()!).ToList();

    // One database per test class: seed once, then every test reads the same data.
    private Task SeedAsync() => factory.EnsureSeededAsync(async () =>
    {
        var catalog = new TestCatalog(factory);
        var perfumes = await CreateCategoryAsync(null, "Ətirlər", "Perfumes");
        var edp = await CreateCategoryAsync(perfumes, "Parfum suyu", "Eau de Parfum");
        var makeup = await catalog.CategoryAsync("Makeup");

        // Default variant at 100 plus a second variant at 50 that alone is on sale (40).
        await catalog.ProductAsync(
            "Dior", "Sauvage", perfumes, "men", price: 100,
            extraVariants: new SaveVariantModel(null, "50 ml", null, null, null, null, 50m, 40m, true, false));
        await catalog.ProductAsync("Chanel", "Coco", edp, "women", price: 200, sale: 150);
        await catalog.ProductAsync("Gucci", "Bloom", edp, "women", price: 80, inStock: false);
        await catalog.ProductAsync("MAC", "Ruby", makeup, "women", price: 50, sale: 25);
        await catalog.ProductAsync("Kidsbrand", "Fun", makeup, "kids", price: 30);
        await catalog.ProductAsync("Hidden", "Draft", perfumes, "women", price: 10, active: false);
    });

    private async Task<Guid> CreateCategoryAsync(Guid? parentId, string nameAz, string nameEn)
    {
        _ = factory.Services;
        using var scope = factory.Services.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<ICreateCategoryCommand>()
            .ExecuteAsync(new CreateCategoryModel(parentId, nameAz, nameEn, 0, true));
    }

    [Fact]
    public async Task Returns_only_active_products_with_total_count()
    {
        var page = await GetAsync();

        Assert.Equal(5, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(5, page.GetProperty("items").GetArrayLength());
        Assert.DoesNotContain("Hidden", Brands(page));
        Assert.Equal(1, page.GetProperty("page").GetInt32());
        Assert.Equal(24, page.GetProperty("pageSize").GetInt32());
    }

    [Theory]
    [InlineData("etir")]
    [InlineData("ƏTİR")]
    [InlineData("ətir")]
    public async Task Search_matches_without_azerbaijani_letters(string q)
    {
        var page = await GetAsync($"?q={Uri.EscapeDataString(q)}");

        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Contains("Dior", Brands(page));
        Assert.DoesNotContain("MAC", Brands(page));
    }

    [Fact]
    public async Task Search_requires_all_tokens()
    {
        Assert.Equal(1, (await GetAsync("?q=dior%20sauvage")).GetProperty("totalCount").GetInt32());
        Assert.Equal(0, (await GetAsync("?q=dior%20xyz")).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Search_treats_like_wildcards_as_plain_text()
    {
        Assert.Equal(0, (await GetAsync("?q=%25")).GetProperty("totalCount").GetInt32());
        Assert.Equal(0, (await GetAsync("?q=di_r")).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Category_filter_includes_subcategories()
    {
        var parent = await GetAsync("?category=perfumes");
        var child = await GetAsync("?category=eau-de-parfum");

        Assert.Equal(3, parent.GetProperty("totalCount").GetInt32());
        Assert.Equal(["Chanel", "Dior", "Gucci"], Brands(parent).Order().ToList());
        Assert.Equal(2, child.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Audience_filter_matches_code_and_slug()
    {
        Assert.Equal(["Dior"], Brands(await GetAsync("?audience=men")));
        Assert.Equal(["Dior"], Brands(await GetAsync("?audience=kisiler")));
        Assert.Equal(3, (await GetAsync("?audience=women")).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task On_sale_returns_products_with_any_discounted_variant()
    {
        var page = await GetAsync("?onSale=true");

        Assert.Equal(["Chanel", "Dior", "MAC"], Brands(page).Order().ToList());
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Price_ascending_uses_default_variant_effective_price()
    {
        var page = await GetAsync("?sort=priceAsc");

        var prices = page.GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("defaultVariant"))
            .Select(v => v.GetProperty("salePrice").ValueKind == JsonValueKind.Null
                ? v.GetProperty("price").GetDecimal()
                : v.GetProperty("salePrice").GetDecimal())
            .ToList();
        Assert.Equal(25m, prices[0]);
        Assert.Equal(prices.Order().ToList(), prices);
        Assert.Equal("MAC", Brands(page)[0]);
    }

    [Fact]
    public async Task Discount_sort_puts_highest_discount_first()
    {
        var page = await GetAsync("?sort=discount");

        var items = page.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal("MAC", items[0].GetProperty("brand").GetString());
        Assert.Equal(50, items[0].GetProperty("maxDiscountPercent").GetInt32());
        Assert.Equal(50, items[0].GetProperty("defaultVariant").GetProperty("discountPercent").GetInt32());
        Assert.Equal("Chanel", items[1].GetProperty("brand").GetString());
    }

    // Dior Sauvage: default variant 100, second variant 50 on sale at 40; the default variant is not on sale.
    [Fact]
    public async Task PriceAsc_uses_default_variant_price()
    {
        var page = await GetAsync("?sort=priceAsc");

        Assert.Equal(["MAC", "Kidsbrand", "Gucci", "Dior", "Chanel"], Brands(page));
    }

    [Fact]
    public async Task OnSale_matches_when_any_variant_is_on_sale()
    {
        var page = await GetAsync("?onSale=true");

        var dior = page.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("brand").GetString() == "Dior");
        Assert.Equal(JsonValueKind.Null, dior.GetProperty("defaultVariant").GetProperty("salePrice").ValueKind);
    }

    [Fact]
    public async Task Max_discount_comes_from_any_variant()
    {
        var page = await GetAsync("?sort=discount");

        var items = page.GetProperty("items").EnumerateArray().ToList();
        var dior = items.Single(i => i.GetProperty("brand").GetString() == "Dior");
        Assert.Equal(20, dior.GetProperty("maxDiscountPercent").GetInt32());
        Assert.Equal(["MAC", "Chanel", "Dior"], items.Take(3).Select(i => i.GetProperty("brand").GetString()));
    }
    [Fact]
    public async Task Out_of_stock_products_come_last_in_recommended()
    {
        var page = await GetAsync("?sort=recommended");

        var items = page.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal("Gucci", items[^1].GetProperty("brand").GetString());
        Assert.False(items[^1].GetProperty("inStock").GetBoolean());
        Assert.All(items.Take(4), i => Assert.True(i.GetProperty("inStock").GetBoolean()));
    }

    [Fact]
    public async Task Paging_returns_requested_slice()
    {
        var first = await GetAsync("?pageSize=2&page=1");
        var second = await GetAsync("?pageSize=2&page=2");
        var third = await GetAsync("?pageSize=2&page=3");

        Assert.Equal(2, second.GetProperty("items").GetArrayLength());
        Assert.Equal(2, second.GetProperty("page").GetInt32());
        Assert.Equal(2, second.GetProperty("pageSize").GetInt32());
        Assert.Equal(5, second.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, third.GetProperty("items").GetArrayLength());
        Assert.Empty(Brands(first).Intersect(Brands(second)));
        Assert.Empty(Brands(second).Intersect(Brands(third)));
    }

    [Fact]
    public async Task Bad_query_values_do_not_fail()
    {
        var page = await GetAsync("?page=0&pageSize=1000&sort=banana");

        Assert.Equal(1, page.GetProperty("page").GetInt32());
        Assert.Equal(60, page.GetProperty("pageSize").GetInt32());
        Assert.Equal(5, page.GetProperty("items").GetArrayLength());

        var zero = await GetAsync("?pageSize=0&page=-5&lang=xx");
        Assert.Equal(1, zero.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, zero.GetProperty("page").GetInt32());

        foreach (var unknown in new[] { "?audience=aliens", "?category=nope", "?audience=%27%3BDROP%20TABLE%20products%3B--" })
        {
            var empty = await GetAsync(unknown);
            Assert.Equal(0, empty.GetProperty("items").GetArrayLength());
            Assert.Equal(0, empty.GetProperty("totalCount").GetInt32());
        }
    }
}

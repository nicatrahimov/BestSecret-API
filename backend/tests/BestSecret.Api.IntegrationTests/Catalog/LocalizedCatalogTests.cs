using System.Net.Http.Json;
using System.Text.Json;
using BestSecret.Api.IntegrationTests.Infrastructure;
using BestSecret.Products.Models;

namespace BestSecret.Api.IntegrationTests.Catalog;

public sealed class LocalizedCatalogTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    [Fact]
    public async Task Name_sort_uses_the_requested_language_within_a_brand()
    {
        var catalog = new TestCatalog(factory);
        var category = await catalog.CategoryAsync("Localized names");
        var audience = await catalog.AudienceIdAsync("women");
        var variant = new SaveVariantModel(null, "50 ml", null, null, null, null, 100, null, true, true);
        await catalog.SaveProductAsync(null, new SaveProductModel("Dior", "Atlas", "Zest", "atlas-az", "zest-en", null, null, true,
            false, false, false, 0, null, [category], [audience], [variant]));
        await catalog.SaveProductAsync(null, new SaveProductModel("Dior", "Zərif", "Amber", "zerif-az", "amber-en", null, null, true,
            false, false, false, 0, null, [category], [audience], [variant]));
        using var client = factory.CreateClient();
        var cancellationToken = TestContext.Current.CancellationToken;

        var az = await client.GetFromJsonAsync<JsonElement>("api/v1/products?sort=name&lang=az", cancellationToken);
        var en = await client.GetFromJsonAsync<JsonElement>("api/v1/products?sort=name&lang=en", cancellationToken);

        Assert.Equal(["atlas-az", "zerif-az"], az.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("slugAz").GetString()));
        Assert.Equal(["amber-en", "zest-en"], en.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("slugEn").GetString()));
    }
}

using System.Xml.Linq;
using BestSecret.Api.IntegrationTests.Infrastructure;

namespace BestSecret.Api.IntegrationTests.Seo;

public sealed class SeoTests(BestSecretApiFactory factory) : IClassFixture<BestSecretApiFactory>
{
    private static readonly XNamespace Sm = "http://www.sitemaps.org/schemas/sitemap/0.9";
    private static readonly XNamespace Xhtml = "http://www.w3.org/1999/xhtml";

    [Fact]
    public async Task Sitemap_lists_home_audiences_categories_and_active_products_in_both_languages()
    {
        var catalog = new TestCatalog(factory);
        var parent = await catalog.CategoryAsync("Fragrance");
        var child = await catalog.CategoryAsync("Perfume", parent);
        var hiddenCategory = await catalog.CategoryAsync("Hidden Category", active: false);
        await catalog.CategoryAsync("Hidden Child", hiddenCategory);
        await catalog.ProductAsync("Dior", "Sauvage", child);
        await catalog.ProductAsync("Dior", "Hidden", child, active: false);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("sitemap.xml", TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.Equal("application/xml", response.Content.Headers.ContentType?.MediaType);
        var xml = XDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var urls = xml.Root!.Elements(Sm + "url").ToDictionary(u => u.Element(Sm + "loc")!.Value);

        Assert.Contains("https://bestsecret.test/", urls.Keys);
        Assert.Contains("https://bestsecret.test/en", urls.Keys);
        Assert.Contains("https://bestsecret.test/mehsullar", urls.Keys);
        Assert.Contains("https://bestsecret.test/en/products", urls.Keys);
        Assert.Contains("https://bestsecret.test/qadinlar", urls.Keys);
        Assert.Contains("https://bestsecret.test/en/women", urls.Keys);
        Assert.Contains("https://bestsecret.test/kateqoriya/fragrance", urls.Keys);
        Assert.Contains("https://bestsecret.test/en/category/perfume", urls.Keys);

        var product = urls["https://bestsecret.test/mehsul/sauvage"];
        Assert.Contains(product.Elements(Xhtml + "link"),
            l => l.Attribute("hreflang")!.Value == "en" && l.Attribute("href")!.Value == "https://bestsecret.test/en/product/sauvage");
        Assert.Contains(product.Elements(Xhtml + "link"),
            l => l.Attribute("hreflang")!.Value == "x-default" && l.Attribute("href")!.Value == "https://bestsecret.test/mehsul/sauvage");
        Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", product.Element(Sm + "lastmod")!.Value);
        Assert.Contains("https://bestsecret.test/en/product/sauvage", urls.Keys);
        Assert.Contains(urls["https://bestsecret.test/en/product/sauvage"].Elements(Xhtml + "link"),
            l => l.Attribute("hreflang")!.Value == "az" && l.Attribute("href")!.Value == "https://bestsecret.test/mehsul/sauvage");
        Assert.All(urls.Where(entry => !entry.Key.Contains("/mehsul/") && !entry.Key.Contains("/en/product/")),
            entry => Assert.Null(entry.Value.Element(Sm + "lastmod")));
        Assert.DoesNotContain(urls.Keys, k => k.Contains("hidden"));
    }

    [Fact]
    public async Task Robots_points_to_sitemap()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("robots.txt", TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        var text = (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ReplaceLineEndings("\n");
        Assert.Equal(
            "User-agent: *\nDisallow: /admin\nDisallow: /api/\nSitemap: https://bestsecret.test/sitemap.xml\n",
            text);
    }
}

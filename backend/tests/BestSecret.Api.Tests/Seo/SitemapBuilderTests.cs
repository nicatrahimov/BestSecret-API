using System.Xml.Linq;
using BestSecret.Api.Features.Seo;

namespace BestSecret.Api.Tests.Seo;

public sealed class SitemapBuilderTests
{
    private readonly SitemapBuilder _builder = new();

    private readonly XNamespace _sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
    private readonly XNamespace _xhtml = "http://www.w3.org/1999/xhtml";

    private List<XElement> Urls(string xml) => XDocument.Parse(xml).Root!.Elements(_sitemap + "url").ToList();

    private string Loc(XElement url) => url.Element(_sitemap + "loc")!.Value;

    private string Alternate(XElement url, string language) =>
        url.Elements(_xhtml + "link").Single(l => l.Attribute("hreflang")!.Value == language).Attribute("href")!.Value;

    [Fact]
    public void Each_page_yields_an_az_and_an_en_entry()
    {
        var xml = _builder.Build(new Uri("https://bestsecret.az"), [("/mehsul/ətir", "/en/product/perfume", null)]);

        var urls = Urls(xml);

        Assert.Equal(
            ["https://bestsecret.az/mehsul/ətir", "https://bestsecret.az/en/product/perfume"], urls.Select(Loc));
    }

    [Fact]
    public void Home_page_is_the_base_url_and_en_home()
    {
        var xml = _builder.Build(new Uri("https://bestsecret.az"), [("/", "/en", null)]);

        Assert.Equal(["https://bestsecret.az/", "https://bestsecret.az/en"], Urls(xml).Select(Loc));
    }

    [Fact]
    public void Both_entries_carry_az_en_and_x_default_alternates_with_x_default_on_the_az_url()
    {
        var xml = _builder.Build(new Uri("https://bestsecret.az"), [("/kateqoriya/etir", "/en/category/perfume", null)]);

        foreach (var url in Urls(xml))
        {
            Assert.Equal("https://bestsecret.az/kateqoriya/etir", Alternate(url, "az"));
            Assert.Equal("https://bestsecret.az/en/category/perfume", Alternate(url, "en"));
            Assert.Equal("https://bestsecret.az/kateqoriya/etir", Alternate(url, "x-default"));
            Assert.Equal(3, url.Elements(_xhtml + "link").Count());
        }
    }

    [Fact]
    public void Lastmod_is_written_as_yyyy_MM_dd_on_both_entries()
    {
        var xml = _builder.Build(
            new Uri("https://bestsecret.az"), [("/mehsul/a", "/en/product/a", new DateTime(2026, 3, 7, 23, 59, 0))]);

        Assert.All(Urls(xml), url => Assert.Equal("2026-03-07", url.Element(_sitemap + "lastmod")!.Value));
    }

    [Fact]
    public void Pages_without_a_date_have_no_lastmod()
    {
        var xml = _builder.Build(new Uri("https://bestsecret.az"), [("/women", "/en/women", null)]);

        Assert.All(Urls(xml), url => Assert.Null(url.Element(_sitemap + "lastmod")));
    }

    [Theory]
    [InlineData("https://bestsecret.az")]
    [InlineData("https://bestsecret.az/")]
    public void Base_url_with_or_without_trailing_slash_gives_no_double_slash(string baseUrl)
    {
        var xml = _builder.Build(new Uri(baseUrl), [("/women", "/en/women", null), ("/", "/en", null)]);

        Assert.All(Urls(xml), url => Assert.DoesNotContain("//", Loc(url).Replace("https://", "")));
        Assert.Equal("https://bestsecret.az/women", Loc(Urls(xml)[0]));
    }

    [Fact]
    public void Output_is_a_utf_8_xml_document_with_the_sitemap_namespace()
    {
        var xml = _builder.Build(new Uri("https://bestsecret.az"), []);

        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", xml);
        Assert.Equal(_sitemap + "urlset", XDocument.Parse(xml).Root!.Name);
    }
}

using System.Collections.Immutable;
using System.Xml.Linq;
using BestSecret.Api.Features.Seo;
using BestSecret.Audiences.Models;
using BestSecret.Audiences.Queries;
using BestSecret.Categories.Models;
using BestSecret.Categories.Queries;
using BestSecret.Configuration;
using BestSecret.Configuration.Global;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace BestSecret.Api.Tests.Seo;

public sealed class SeoControllerTests
{
    private readonly IBestSecretConfiguration _configuration = Substitute.For<IBestSecretConfiguration>();
    private readonly IGetAudiencesQuery _audiences = Substitute.For<IGetAudiencesQuery>();
    private readonly IGetActiveCategoryTreeQuery _categories = Substitute.For<IGetActiveCategoryTreeQuery>();
    private readonly IGetActiveProductSlugsQuery _products = Substitute.For<IGetActiveProductSlugsQuery>();
    private readonly SitemapBuilder _sitemapBuilder = new();
    private readonly SeoController _controller;

    public SeoControllerTests()
    {
        _audiences.QueryAsync().Returns(ImmutableList<AudienceModel>.Empty);
        _categories.QueryAsync().Returns(ImmutableList<CategoryNodeModel>.Empty);
        _products.QueryAsync().Returns(ImmutableList<ProductSlugsModel>.Empty);
        _controller = new SeoController(_configuration, _audiences, _categories, _products, _sitemapBuilder);
    }

    private void UseBaseUrl(string baseUrl) =>
        _configuration.Global.Returns(
            new GlobalConfiguration(new DatabaseConfiguration(""), new SiteConfiguration(new Uri(baseUrl)), new ApiConfiguration(false),
                new JwtConfiguration(""), new AdminConfiguration(null, null, 5), new StorageConfiguration("")));

    [Theory]
    [InlineData("https://bestsecret.test")]
    [InlineData("https://bestsecret.test/")]
    public void Robots_is_the_exact_text_pointing_to_the_sitemap(string baseUrl)
    {
        UseBaseUrl(baseUrl);

        var result = Assert.IsType<ContentResult>(_controller.Robots());

        Assert.Equal("text/plain", result.ContentType);
        Assert.Equal(
            "User-agent: *\nDisallow: /admin\nDisallow: /api/\nSitemap: https://bestsecret.test/sitemap.xml\n",
            result.Content);
    }

    [Fact]
    public async Task Sitemap_lists_home_audiences_nested_categories_and_products_as_xml()
    {
        UseBaseUrl("https://bestsecret.test");
        _audiences.QueryAsync().Returns(
            [new AudienceModel(Guid.NewGuid(), "women", "Qadın", "Women", "qadin", "women", null, null, null, 0)]);
        var child = new CategoryNodeModel(Guid.NewGuid(), "Uşaq", "Kids", "usaq", "kids", null, 0, []);
        _categories.QueryAsync().Returns(
            [new CategoryNodeModel(Guid.NewGuid(), "Ətir", "Perfume", "etir", "perfume", null, 0, [child])]);
        _products.QueryAsync().Returns([new ProductSlugsModel("mehsul-az", "product-en", new DateTime(2026, 1, 2))]);

        var result = Assert.IsType<ContentResult>(await _controller.Sitemap());

        Assert.Equal("application/xml", result.ContentType);
        var document = XDocument.Parse(result.Content!);
        var locs = document.Descendants()
            .Where(e => e.Name.LocalName == "loc").Select(e => e.Value).ToList();
        Assert.Equal(
            [
                "https://bestsecret.test/", "https://bestsecret.test/en",
                "https://bestsecret.test/mehsullar", "https://bestsecret.test/en/products",
                "https://bestsecret.test/qadin", "https://bestsecret.test/en/women",
                "https://bestsecret.test/kateqoriya/etir", "https://bestsecret.test/en/category/perfume",
                "https://bestsecret.test/kateqoriya/usaq", "https://bestsecret.test/en/category/kids",
                "https://bestsecret.test/mehsul/mehsul-az", "https://bestsecret.test/en/product/product-en"
            ],
            locs);
        var lastmods = document.Descendants()
            .Where(e => e.Name.LocalName == "lastmod").Select(e => e.Value);
        Assert.Equal(["2026-01-02", "2026-01-02"], lastmods);
    }
}

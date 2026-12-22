using BestSecret.Audiences.Queries;
using BestSecret.Categories.Models;
using BestSecret.Categories.Queries;
using BestSecret.Configuration;
using BestSecret.Products.Queries;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Seo;

[ApiController]
public sealed class SeoController(
    IBestSecretConfiguration configuration,
    IGetAudiencesQuery getAudiencesQuery,
    IGetActiveCategoryTreeQuery getCategoryTreeQuery,
    IGetActiveProductSlugsQuery getProductSlugsQuery,
    ISitemapBuilder sitemapBuilder) : ControllerBase
{
    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap()
    {
        var pages = new List<(string Az, string En, DateTime? LastMod)> { ("/", "/en", null), ("/mehsullar", "/en/products", null) };

        foreach (var audience in await getAudiencesQuery.QueryAsync())
        {
            pages.Add(($"/{audience.SlugAz}", $"/en/{audience.SlugEn}", null));
        }

        AddCategories(pages, await getCategoryTreeQuery.QueryAsync());

        foreach (var product in await getProductSlugsQuery.QueryAsync())
        {
            pages.Add(($"/mehsul/{product.SlugAz}", $"/en/product/{product.SlugEn}", product.UpdatedAt));
        }

        var xml = sitemapBuilder.Build(configuration.Global.Site.BaseUrl, pages);

        return Content(xml, "application/xml");
    }

    [HttpGet("/robots.txt")]
    public IActionResult Robots()
    {
        var baseUrl = configuration.Global.Site.BaseUrl.AbsoluteUri.TrimEnd('/');
        var text = $"User-agent: *\nDisallow: /admin\nDisallow: /api/\nSitemap: {baseUrl}/sitemap.xml\n";

        return Content(text, "text/plain");
    }

    private void AddCategories(List<(string Az, string En, DateTime? LastMod)> pages, IEnumerable<CategoryNodeModel> nodes)
    {
        foreach (var node in nodes)
        {
            pages.Add(($"/kateqoriya/{node.SlugAz}", $"/en/category/{node.SlugEn}", null));
            AddCategories(pages, node.Children);
        }
    }
}

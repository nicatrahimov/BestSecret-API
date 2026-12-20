using BestSecret.Api.Features.Products.Requests;
using BestSecret.Products.Models;

namespace BestSecret.Api.Tests.Products;

public sealed class GetProductsRequestTests
{
    [Fact]
    public void Defaults_are_page_1_size_24_recommended_az()
    {
        var filter = new GetProductsRequest().ToFilter();

        Assert.Equal((1, 24, CatalogSort.Recommended, "az"), (filter.Page, filter.PageSize, filter.Sort, filter.Lang));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    [InlineData(1, 1)]
    [InlineData(7, 7)]
    public void Page_is_at_least_one(int page, int expected)
    {
        Assert.Equal(expected, new GetProductsRequest { Page = page }.ToFilter().Page);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(30, 30)]
    [InlineData(60, 60)]
    [InlineData(61, 60)]
    [InlineData(1000, 60)]
    public void Page_size_is_clamped_between_1_and_60(int pageSize, int expected)
    {
        Assert.Equal(expected, new GetProductsRequest { PageSize = pageSize }.ToFilter().PageSize);
    }

    [Theory]
    [InlineData("priceAsc", CatalogSort.PriceAsc)]
    [InlineData("PRICEDESC", CatalogSort.PriceDesc)]
    [InlineData("name", CatalogSort.Name)]
    [InlineData("discount", CatalogSort.Discount)]
    [InlineData("recommended", CatalogSort.Recommended)]
    [InlineData("bogus", CatalogSort.Recommended)]
    [InlineData("99", CatalogSort.Recommended)]
    [InlineData("", CatalogSort.Recommended)]
    [InlineData(null, CatalogSort.Recommended)]
    public void Sort_is_parsed_case_insensitively_and_unknown_values_fall_back_to_recommended(string? sort, CatalogSort expected)
    {
        Assert.Equal(expected, new GetProductsRequest { Sort = sort }.ToFilter().Sort);
    }

    [Theory]
    [InlineData("en", "en")]
    [InlineData("EN", "en")]
    [InlineData("az", "az")]
    [InlineData("ru", "az")]
    [InlineData(null, "az")]
    public void Lang_is_en_only_for_en(string? lang, string expected)
    {
        Assert.Equal(expected, new GetProductsRequest { Lang = lang }.ToFilter().Lang);
    }

    [Fact]
    public void Filters_are_passed_through()
    {
        var filter = new GetProductsRequest
        {
            Audience = "women", Category = "etir", Q = "chanel", OnSale = true, Featured = true, BestSeller = true, IsNew = true
        }.ToFilter();

        Assert.Equal(("women", "etir", "chanel", true, true, true, true),
            (filter.Audience, filter.Category, filter.Query, filter.OnSale, filter.Featured, filter.BestSeller, filter.IsNew));
    }
}

using BestSecret.Api.Features.Admin.Products.Requests;
using BestSecret.Products.Models;

namespace BestSecret.Api.Tests.Products;

public sealed class GetAdminProductsRequestTests
{
    [Fact]
    public void Defaults_are_all_statuses_page_1_size_25()
    {
        var filter = new GetAdminProductsRequest().ToFilter();

        Assert.Equal((null, AdminProductStatus.All, null, null, 1, 25), (filter.Query, filter.Status, filter.CategoryId, filter.AudienceCode, filter.Page, filter.PageSize));
    }

    [Fact]
    public void Values_are_passed_through()
    {
        var id = Guid.NewGuid();

        var filter = new GetAdminProductsRequest
        {
            Q = "bleu", Status = AdminProductStatus.NeedsAttention, CategoryId = id, Audience = "men", Page = 2, PageSize = 10
        }.ToFilter();

        Assert.Equal(("bleu", AdminProductStatus.NeedsAttention, id, "men", 2, 10), (filter.Query, filter.Status, filter.CategoryId, filter.AudienceCode, filter.Page, filter.PageSize));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    [InlineData(7, 7)]
    public void Page_is_at_least_one(int page, int expected)
    {
        Assert.Equal(expected, new GetAdminProductsRequest { Page = page }.ToFilter().Page);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(100, 100)]
    [InlineData(101, 100)]
    public void Page_size_is_clamped_to_1_and_100(int size, int expected)
    {
        Assert.Equal(expected, new GetAdminProductsRequest { PageSize = size }.ToFilter().PageSize);
    }
}

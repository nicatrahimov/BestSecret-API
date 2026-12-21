using System.Collections.Immutable;
using BestSecret.Products.Implementation.Queries;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;
using BestSecret.Sql.Queries;
using NSubstitute;
using BestSecret.Common.Implementation.Pricing;
using BestSecret.Products.Implementation.Mappers;

namespace BestSecret.Products.Tests.Queries;

public sealed class GetAdminProductQueryTests
{
    private readonly IBestSecretSingleOrDefaultQuery<AdminProductRow> _product = Substitute.For<IBestSecretSingleOrDefaultQuery<AdminProductRow>>();
    private readonly IBestSecretQuery<ProductVariantRow> _variants = Substitute.For<IBestSecretQuery<ProductVariantRow>>();
    private readonly IBestSecretQuery<ProductImageModel> _images = Substitute.For<IBestSecretQuery<ProductImageModel>>();
    private readonly IBestSecretQuery<Guid> _categories = Substitute.For<IBestSecretQuery<Guid>>();
    private readonly IBestSecretQuery<Guid> _audiences = Substitute.For<IBestSecretQuery<Guid>>();

    private GetAdminProductQuery Query => new(_product, _variants, _images, _categories, _audiences, new AdminProductMapper(new PriceCalculator()));

    [Fact]
    public async Task Missing_product_skips_children()
    {
        Assert.Null(await Query.QueryAsync(Guid.CreateVersion7()));
        await _variants.DidNotReceiveWithAnyArgs().QueryAsync("");
    }

    [Fact]
    public async Task Maps_product_and_distinguishes_category_and_audience_links()
    {
        var id = Guid.CreateVersion7();
        var row = new AdminProductRow(id, "Brand", "Ad", "Name", "ad", "name", null, null, true, false, true, false, 2, null, DateTime.UtcNow);
        _product.QueryAsync(Arg.Any<string>(), Arg.Any<object>()).Returns(row);
        var category = Guid.CreateVersion7();
        var audience = Guid.CreateVersion7();
        _categories.QueryAsync(Arg.Is<string>(s => s.Contains("product_categories")), Arg.Any<object>()).Returns(ImmutableList.Create(category));
        _audiences.QueryAsync(Arg.Is<string>(s => s.Contains("product_audiences")), Arg.Any<object>()).Returns(ImmutableList.Create(audience));
        _variants.QueryAsync(Arg.Any<string>(), Arg.Any<object>()).Returns(ImmutableList<ProductVariantRow>.Empty);
        _images.QueryAsync(Arg.Any<string>(), Arg.Any<object>()).Returns(ImmutableList.Create(new ProductImageModel(id, "key", null, null, 10, 20)));
        var result = await Query.QueryAsync(id);
        Assert.NotNull(result);
        Assert.Equal(id, result.Id);
        Assert.Equal(category, Assert.Single(result.CategoryIds));
        Assert.Equal(audience, Assert.Single(result.AudienceIds));
        Assert.Equal("key", Assert.Single(result.Images).FileKey);
    }
}

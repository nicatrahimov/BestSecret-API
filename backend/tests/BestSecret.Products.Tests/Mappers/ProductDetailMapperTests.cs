using System.Collections.Immutable;
using BestSecret.Common.Implementation.Pricing;
using BestSecret.Products.Implementation.Mappers;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;

namespace BestSecret.Products.Tests.Mappers;

public sealed class ProductDetailMapperTests
{
    private readonly ProductDetailMapper _mapper = new(new PriceCalculator());

    private ProductDetailRow Row() =>
        new(Guid.NewGuid(), "ətir", "perfume", "Chanel", "Ətir", "Perfume", "təsvir", "description", true, false, true);

    private ProductVariantRow Variant(decimal price, decimal? salePrice, bool isDefault) =>
        new(Guid.NewGuid(), "50 ml", "Qırmızı", "Red", "red", "#ff0000", price, salePrice, true, isDefault);

    [Fact]
    public void Variants_keep_their_order_and_get_a_discount_percent()
    {
        var plain = Variant(100m, null, true);
        var sale = Variant(250m, 199m, false);

        var detail = _mapper.ToDetail(Row(), [plain, sale], [], [], []);

        Assert.Equal([plain.Id, sale.Id], detail.Variants.Select(v => v.Id));
        Assert.Equal([0, 20], detail.Variants.Select(v => v.DiscountPercent));
        Assert.Equal(199m, detail.Variants[1].SalePrice);
        Assert.Equal("#ff0000", detail.Variants[0].ColorHex);
        Assert.True(detail.Variants[0].IsDefault);
    }

    [Fact]
    public void Images_categories_and_audiences_pass_through_in_the_given_order()
    {
        var images = ImmutableList.Create(
            new ProductImageModel(Guid.NewGuid(), "b", null, null, 1, 1),
            new ProductImageModel(Guid.NewGuid(), "a", null, null, 1, 1));
        var categories = ImmutableList.Create(new ProductCategoryRefModel(Guid.NewGuid(), "az", "en", "Az", "En"));

        var detail = _mapper.ToDetail(Row(), [Variant(10m, null, true)], images, categories, ["women", "men"]);

        Assert.Equal(["b", "a"], detail.Images.Select(i => i.FileKey));
        Assert.Equal(categories, detail.Categories);
        Assert.Equal(["women", "men"], detail.AudienceCodes);
    }

    [Fact]
    public void Product_fields_are_copied_from_the_row()
    {
        var row = Row();

        var detail = _mapper.ToDetail(row, [], [], [], []);

        Assert.Equal(
            (row.Id, "ətir", "perfume", "Chanel", "Ətir", "Perfume", "təsvir", "description", true, false, true),
            (detail.Id, detail.SlugAz, detail.SlugEn, detail.Brand, detail.NameAz, detail.NameEn,
                detail.DescriptionAz, detail.DescriptionEn, detail.IsFeatured, detail.IsBestSeller, detail.IsNew));
        Assert.Empty(detail.Variants);
    }
}

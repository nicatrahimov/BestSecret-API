using BestSecret.Common.Implementation.Pricing;
using BestSecret.Products.Implementation.Mappers;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;

namespace BestSecret.Products.Tests.Mappers;

public sealed class AdminProductMapperTests
{
    private readonly AdminProductMapper _mapper = new(new PriceCalculator());

    private readonly DateTime _updatedAt = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

    private AdminProductRow Row() =>
        new(Guid.NewGuid(), "Chanel", "Ətir", "Perfume", "etir", "perfume", "təsvir", "description",
            false, true, false, true, 4, "ext-1", _updatedAt);

    private ProductVariantRow Variant(decimal price, decimal? salePrice, bool isDefault) =>
        new(Guid.NewGuid(), "50 ml", null, null, null, null, price, salePrice, true, isDefault);

    [Fact]
    public void Product_fields_and_ids_are_copied_including_inactive_state()
    {
        var row = Row();
        var categoryIds = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var audienceIds = new[] { Guid.NewGuid() };

        var model = _mapper.ToModel(row, [], [], [.. categoryIds], [.. audienceIds]);

        Assert.Equal(row.Id, model.Id);
        Assert.Equal(("Chanel", "Ətir", "Perfume", "etir", "perfume"), (model.Brand, model.NameAz, model.NameEn, model.SlugAz, model.SlugEn));
        Assert.Equal(("təsvir", "description"), (model.DescriptionAz, model.DescriptionEn));
        Assert.Equal((false, true, false, true), (model.IsActive, model.IsFeatured, model.IsBestSeller, model.IsNew));
        Assert.Equal((4, "ext-1", _updatedAt), (model.SortOrder, model.ExternalRef, model.UpdatedAt));
        Assert.Equal(categoryIds, model.CategoryIds);
        Assert.Equal(audienceIds, model.AudienceIds);
    }

    [Fact]
    public void Variants_keep_their_order_and_get_a_discount_percent()
    {
        var plain = Variant(100m, null, true);
        var sale = Variant(250m, 199m, false);

        var model = _mapper.ToModel(Row(), [plain, sale], [], [], []);

        Assert.Equal([plain.Id, sale.Id], model.Variants.Select(v => v.Id));
        Assert.Equal([0, 20], model.Variants.Select(v => v.DiscountPercent));
        Assert.Equal([true, false], model.Variants.Select(v => v.IsDefault));
    }

    [Fact]
    public void Images_pass_through_in_the_given_order()
    {
        var images = new[]
        {
            new ProductImageModel(Guid.NewGuid(), "b", null, null, 1, 1),
            new ProductImageModel(Guid.NewGuid(), "a", "alt", null, 2, 2)
        };

        var model = _mapper.ToModel(Row(), [], [.. images], [], []);

        Assert.Equal(images, model.Images);
    }
}

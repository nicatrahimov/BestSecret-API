using BestSecret.Common.Implementation.Pricing;
using BestSecret.Products.Implementation.Mappers;
using BestSecret.Products.Implementation.Queries.Rows;

namespace BestSecret.Products.Tests.Mappers;

public sealed class CatalogItemMapperTests
{
    private readonly CatalogItemMapper _mapper = new(new PriceCalculator());

    private readonly Guid _productId = Guid.NewGuid();

    private CatalogItemRow Row() =>
        new(_productId, "ətir", "perfume", "Chanel", "Ətir", "Perfume", "img/1", true, false, true, true, 3);

    private CatalogVariantRow Variant(decimal price, decimal? salePrice, bool isDefault, string volume = "50 ml") =>
        new(_productId, Guid.NewGuid(), volume, null, null, null, null, price, salePrice, true, isDefault);

    [Fact]
    public void No_variants_gives_null()
    {
        Assert.Null(_mapper.ToItem(Row(), []));
    }

    [Fact]
    public void Default_variant_is_chosen_over_earlier_variants()
    {
        var first = Variant(100m, null, false, "30 ml");
        var defaultVariant = Variant(200m, 150m, true, "100 ml");

        var item = _mapper.ToItem(Row(), [first, defaultVariant]);

        Assert.NotNull(item);
        Assert.Equal(defaultVariant.Id, item.DefaultVariant.Id);
        Assert.Equal("100 ml", item.DefaultVariant.Volume);
        Assert.True(item.DefaultVariant.IsDefault);
    }

    [Fact]
    public void First_variant_is_used_when_none_is_default()
    {
        var first = Variant(100m, null, false, "30 ml");
        var second = Variant(200m, null, false, "100 ml");

        var item = _mapper.ToItem(Row(), [first, second]);

        Assert.NotNull(item);
        Assert.Equal(first.Id, item.DefaultVariant.Id);
    }

    [Fact]
    public void Default_variant_discount_percent_uses_its_own_prices()
    {
        var item = _mapper.ToItem(Row(), [Variant(250m, 199m, true)]);

        Assert.NotNull(item);
        Assert.Equal(20, item.DefaultVariant.DiscountPercent);
        Assert.Equal(250m, item.DefaultVariant.Price);
        Assert.Equal(199m, item.DefaultVariant.SalePrice);
    }

    [Fact]
    public void Max_discount_is_the_highest_across_all_variants()
    {
        var item = _mapper.ToItem(Row(), [Variant(100m, 90m, true), Variant(100m, 50m, false), Variant(100m, null, false)]);

        Assert.NotNull(item);
        Assert.Equal(50, item.MaxDiscountPercent);
        Assert.Equal(10, item.DefaultVariant.DiscountPercent);
    }

    [Fact]
    public void Product_fields_are_copied_from_the_row()
    {
        var item = _mapper.ToItem(Row(), [Variant(100m, null, true)]);

        Assert.NotNull(item);
        Assert.Equal(
            (_productId, "ətir", "perfume", "Chanel", "Ətir", "Perfume", "img/1", true, false, true, true, 3),
            (item.Id, item.SlugAz, item.SlugEn, item.Brand, item.NameAz, item.NameEn, item.ImageKey,
                item.IsFeatured, item.IsBestSeller, item.IsNew, item.InStock, item.VariantCount));
        Assert.Equal(0, item.MaxDiscountPercent);
    }
}

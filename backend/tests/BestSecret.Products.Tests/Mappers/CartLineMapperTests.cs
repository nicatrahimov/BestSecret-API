using BestSecret.Common.Implementation.Pricing;
using BestSecret.Products.Implementation.Mappers;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;

namespace BestSecret.Products.Tests.Mappers;

public sealed class CartLineMapperTests
{
    private readonly CartLineMapper _mapper = new(new PriceCalculator());

    private CartVariantRow Row(Guid variantId, decimal price, decimal? salePrice, bool inStock) =>
        new(variantId, Guid.NewGuid(), "ətir", "perfume", "Chanel", "Ətir", "Perfume", "img/1", "50 ml",
            "Qırmızı", "Red", "red", price, salePrice, inStock);

    [Fact]
    public void In_stock_line_is_ok_with_effective_price_times_quantity()
    {
        var variantId = Guid.NewGuid();
        var row = Row(variantId, 250m, 199m, inStock: true);

        var result = _mapper.ToResult(new CartLineModel(variantId, 2), row);

        Assert.Equal(CartLineStatus.Ok, result.Status);
        Assert.Equal(398m, result.LineTotal);
        Assert.Equal(20, result.DiscountPercent);
        Assert.Equal((250m, 199m, 2), (result.Price, result.SalePrice, result.Quantity));
    }

    [Fact]
    public void Out_of_stock_line_keeps_details_but_has_zero_total()
    {
        var variantId = Guid.NewGuid();
        var row = Row(variantId, 250m, 199m, inStock: false);

        var result = _mapper.ToResult(new CartLineModel(variantId, 3), row);

        Assert.Equal(CartLineStatus.OutOfStock, result.Status);
        Assert.Equal(0m, result.LineTotal);
        Assert.Equal(row.ProductId, result.ProductId);
        Assert.Equal("Chanel", result.Brand);
        Assert.Equal(250m, result.Price);
    }

    [Fact]
    public void Row_fields_are_copied_to_the_result()
    {
        var variantId = Guid.NewGuid();
        var row = Row(variantId, 100m, null, inStock: true);

        var result = _mapper.ToResult(new CartLineModel(variantId, 1), row);

        Assert.Equal(
            (variantId, "ətir", "perfume", "Ətir", "Perfume", "img/1", "50 ml", "Qırmızı", "Red", "red"),
            (result.VariantId, result.SlugAz, result.SlugEn, result.NameAz, result.NameEn, result.ImageKey,
                result.Volume, result.ColorAz, result.ColorEn, result.ColorCode));
        Assert.Equal(0, result.DiscountPercent);
        Assert.Equal(100m, result.LineTotal);
    }

    [Fact]
    public void NotFound_line_has_null_details_and_zero_totals()
    {
        var variantId = Guid.NewGuid();

        var result = _mapper.NotFound(new CartLineModel(variantId, 4));

        Assert.Equal(CartLineStatus.NotFound, result.Status);
        Assert.Equal((variantId, 4), (result.VariantId, result.Quantity));
        Assert.Null(result.ProductId);
        Assert.Null(result.SlugAz);
        Assert.Null(result.Brand);
        Assert.Null(result.NameEn);
        Assert.Null(result.Price);
        Assert.Null(result.SalePrice);
        Assert.Equal(0, result.DiscountPercent);
        Assert.Equal(0m, result.LineTotal);
    }
}

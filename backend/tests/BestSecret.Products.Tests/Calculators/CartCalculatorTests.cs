using System.Collections.Immutable;
using BestSecret.Common.Implementation.Pricing;
using BestSecret.Products.Implementation.Calculators;
using BestSecret.Products.Models;

namespace BestSecret.Products.Tests.Calculators;

public sealed class CartCalculatorTests
{
    private readonly CartCalculator _calculator = new(new PriceCalculator());

    private CartLineResultModel Result(
        CartLineStatus status, int quantity, decimal? price, decimal? salePrice) =>
        new(Guid.NewGuid(), quantity, status, null, null, null, null, null, null, null, null, null, null, null,
            price, salePrice, 0, 0m);

    [Fact]
    public void Merge_sums_duplicate_variants_in_first_appearance_order()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();

        var merged = _calculator.Merge([new(b, 1), new(a, 2), new(b, 3), new(c, 1), new(a, 1)]);

        Assert.Equal([new CartLineModel(b, 4), new CartLineModel(a, 3), new CartLineModel(c, 1)], merged);
    }

    [Fact]
    public void Merge_caps_quantity_at_99()
    {
        var variantId = Guid.NewGuid();

        var merged = _calculator.Merge([new(variantId, 60), new(variantId, 60)]);

        Assert.Equal([new CartLineModel(variantId, 99)], merged);
    }

    [Fact]
    public void Merge_of_no_lines_is_empty()
    {
        Assert.Empty(_calculator.Merge([]));
    }

    [Fact]
    public void Summarize_two_sale_lines_gives_total_398_and_savings_102()
    {
        var model = _calculator.Summarize([Result(CartLineStatus.Ok, 2, 250m, 199m)]);

        Assert.Equal(500m, model.Subtotal);
        Assert.Equal(398m, model.Total);
        Assert.Equal(102m, model.Savings);
    }

    [Fact]
    public void Summarize_without_sale_price_has_no_savings()
    {
        var model = _calculator.Summarize([Result(CartLineStatus.Ok, 3, 100m, null)]);

        Assert.Equal(300m, model.Subtotal);
        Assert.Equal(300m, model.Total);
        Assert.Equal(0m, model.Savings);
    }

    [Fact]
    public void Summarize_counts_only_ok_lines_but_returns_all_lines()
    {
        ImmutableList<CartLineResultModel> results =
        [
            Result(CartLineStatus.Ok, 1, 100m, 80m),
            Result(CartLineStatus.OutOfStock, 5, 999m, null),
            Result(CartLineStatus.NotFound, 2, null, null)
        ];

        var model = _calculator.Summarize(results);

        Assert.Equal(100m, model.Subtotal);
        Assert.Equal(80m, model.Total);
        Assert.Equal(20m, model.Savings);
        Assert.Equal(results, model.Lines);
    }

    [Fact]
    public void Summarize_of_no_ok_lines_is_zero()
    {
        var model = _calculator.Summarize([Result(CartLineStatus.NotFound, 1, null, null)]);

        Assert.Equal((0m, 0m, 0m), (model.Subtotal, model.Total, model.Savings));
    }
}

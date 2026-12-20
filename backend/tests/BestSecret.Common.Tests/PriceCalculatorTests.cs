using BestSecret.Common.Implementation.Pricing;

namespace BestSecret.Common.Tests;

public sealed class PriceCalculatorTests
{
    private readonly PriceCalculator _calculator = new();

    [Theory]
    [InlineData(250, 199, 20)]
    [InlineData(310, 265, 15)]
    [InlineData(100, null, 0)]
    [InlineData(100, 100, 0)]
    [InlineData(100, 120, 0)]
    [InlineData(100, 0, 100)]
    [InlineData(3, 2, 33)]
    public void DiscountPercent_RoundsAwayFromZero(int price, int? sale, int expected)
    {
        Assert.Equal(expected, _calculator.DiscountPercent(price, sale));
    }

    [Fact]
    public void DiscountPercent_NegativeSaleIsZero()
    {
        Assert.Equal(0, _calculator.DiscountPercent(100m, -5m));
    }

    [Theory]
    [InlineData(250, 199, 199)]
    [InlineData(100, null, 100)]
    public void Effective_PrefersSalePrice(int price, int? sale, int expected)
    {
        Assert.Equal(expected, _calculator.Effective(price, sale));
    }
}

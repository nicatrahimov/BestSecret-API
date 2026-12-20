using BestSecret.Common.Pricing;

namespace BestSecret.Common.Implementation.Pricing;

internal sealed class PriceCalculator : IPriceCalculator
{
    public decimal Effective(decimal price, decimal? salePrice)
    {
        return salePrice ?? price;
    }

    public int DiscountPercent(decimal price, decimal? salePrice)
    {
        if (salePrice is null || salePrice >= price || salePrice < 0)
        {
            return 0;
        }

        return (int)Math.Round((1 - salePrice.Value / price) * 100, MidpointRounding.AwayFromZero);
    }
}

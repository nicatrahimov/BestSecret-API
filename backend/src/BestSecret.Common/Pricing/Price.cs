namespace BestSecret.Common.Pricing;

public static class Price
{
    public static decimal Effective(decimal price, decimal? salePrice)
    {
        return salePrice ?? price;
    }

    public static int DiscountPercent(decimal price, decimal? salePrice)
    {
        if (salePrice is null || salePrice >= price || salePrice < 0)
        {
            return 0;
        }

        return (int)Math.Round((1 - salePrice.Value / price) * 100, MidpointRounding.AwayFromZero);
    }
}

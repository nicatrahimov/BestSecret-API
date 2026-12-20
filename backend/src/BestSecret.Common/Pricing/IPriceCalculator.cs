namespace BestSecret.Common.Pricing;

public interface IPriceCalculator
{
    decimal Effective(decimal price, decimal? salePrice);

    int DiscountPercent(decimal price, decimal? salePrice);
}

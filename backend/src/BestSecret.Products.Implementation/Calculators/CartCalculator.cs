using System.Collections.Immutable;
using BestSecret.Common.Pricing;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Calculators;

internal sealed class CartCalculator(IPriceCalculator priceCalculator) : ICartCalculator
{
    private const int MaxQuantity = 99;

    public ImmutableList<CartLineModel> Merge(ImmutableList<CartLineModel> lines)
    {
        return lines
            .GroupBy(l => l.VariantId)
            .Select(g => new CartLineModel(g.Key, Math.Min(MaxQuantity, g.Sum(l => l.Quantity))))
            .ToImmutableList();
    }

    public CartValidationModel Summarize(ImmutableList<CartLineResultModel> results)
    {
        var counted = results.Where(r => r.Status == CartLineStatus.Ok).ToList();
        var subtotal = counted.Sum(r => r.Price!.Value * r.Quantity);
        var total = counted.Sum(r => priceCalculator.Effective(r.Price!.Value, r.SalePrice) * r.Quantity);

        return new CartValidationModel(results, subtotal, total, subtotal - total);
    }
}

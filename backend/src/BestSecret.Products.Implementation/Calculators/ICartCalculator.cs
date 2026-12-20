using System.Collections.Immutable;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Calculators;

internal interface ICartCalculator
{
    List<CartLineModel> Merge(ImmutableList<CartLineModel> lines);

    CartValidationModel Summarize(ImmutableList<CartLineResultModel> results);
}

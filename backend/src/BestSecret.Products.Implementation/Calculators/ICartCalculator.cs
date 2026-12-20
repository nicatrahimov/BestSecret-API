using System.Collections.Immutable;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Calculators;

internal interface ICartCalculator
{
    ImmutableList<CartLineModel> Merge(ImmutableList<CartLineModel> lines);

    CartValidationModel Summarize(ImmutableList<CartLineResultModel> results);
}

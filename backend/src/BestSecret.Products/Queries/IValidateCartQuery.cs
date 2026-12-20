using System.Collections.Immutable;
using BestSecret.Products.Models;

namespace BestSecret.Products.Queries;

public interface IValidateCartQuery
{
    /// <summary>
    /// Re-prices the cart lines against the live catalog. Duplicate variants are merged (quantity capped at 99);
    /// unknown variants and variants of inactive products are reported as not found, never as an error.
    /// </summary>
    Task<CartValidationModel> QueryAsync(ImmutableList<CartLineModel> lines);
}

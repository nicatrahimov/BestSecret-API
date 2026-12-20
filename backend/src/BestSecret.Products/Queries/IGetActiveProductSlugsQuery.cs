using System.Collections.Immutable;
using BestSecret.Products.Models;

namespace BestSecret.Products.Queries;

public interface IGetActiveProductSlugsQuery
{
    Task<ImmutableList<ProductSlugsModel>> QueryAsync();
}

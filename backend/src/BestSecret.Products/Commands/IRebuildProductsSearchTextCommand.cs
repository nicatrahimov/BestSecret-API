using System.Collections.Immutable;

namespace BestSecret.Products.Commands;

public interface IRebuildProductsSearchTextCommand
{
    /// <summary>
    /// Recomputes the search text of the given products in one transaction and returns how many were rebuilt.
    /// An empty list does nothing and returns 0.
    /// </summary>
    Task<int> ExecuteAsync(ImmutableList<Guid> productIds);
}

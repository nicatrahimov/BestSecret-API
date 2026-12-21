using BestSecret.Products.Models;

namespace BestSecret.Products.Commands;

public interface ISetProductFlagsCommand
{
    /// <summary>
    /// Sets the given flags. Throws <see cref="Exceptions.ProductNotFoundException"/> for an unknown id, and
    /// <see cref="Exceptions.ProductValidationException"/> when activating a product that breaks the active-product rules.
    /// </summary>
    Task ExecuteAsync(Guid productId, ProductFlagsModel flags);
}

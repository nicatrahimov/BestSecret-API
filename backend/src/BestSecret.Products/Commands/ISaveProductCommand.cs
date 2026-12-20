using BestSecret.Products.Models;

namespace BestSecret.Products.Commands;

public interface ISaveProductCommand
{
    /// <summary>
    /// Creates the product (<paramref name="productId"/> null) or updates it, and returns its id.
    /// Throws <see cref="Exceptions.ProductNotFoundException"/> for an unknown id and
    /// <see cref="Exceptions.ProductValidationException"/> on invalid input; a failed save changes nothing.
    /// </summary>
    Task<Guid> ExecuteAsync(Guid? productId, SaveProductModel model);
}

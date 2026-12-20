namespace BestSecret.Products.Commands;

public interface IDeleteProductCommand
{
    /// <summary>
    /// Deletes the product with its variants, links and images rows, then its image files.
    /// Throws <see cref="Exceptions.ProductNotFoundException"/> for an unknown id.
    /// </summary>
    Task ExecuteAsync(Guid productId);
}

namespace BestSecret.Products.Commands;

public interface IDeleteProductImageCommand
{
    /// <summary>
    /// Deletes the image row, then its files. Throws <see cref="Exceptions.ProductImageNotFoundException"/>
    /// when the product has no such image (including an unknown product).
    /// </summary>
    Task ExecuteAsync(Guid productId, Guid imageId);
}

using System.Collections.Immutable;
using BestSecret.Products.Models;

namespace BestSecret.Products.Commands;

public interface IAddProductImagesCommand
{
    /// <summary>
    /// Stores each stream through the image store, then inserts the rows after the product's last image.
    /// Throws <see cref="Exceptions.ProductNotFoundException"/> (before any file is written) for an unknown product;
    /// when a file or the insert fails, every file stored so far is deleted and the failure is rethrown.
    /// The caller owns and disposes the streams.
    /// </summary>
    Task<ImmutableList<ProductImageModel>> ExecuteAsync(Guid productId, ImmutableList<Stream> files);
}

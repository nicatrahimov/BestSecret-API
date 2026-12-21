using System.Collections.Immutable;
using BestSecret.Products.Models;

namespace BestSecret.Products.Commands;

public interface IReorderProductImagesCommand
{
    /// <summary>
    /// Sets each image's sort order to its list index and its alt texts. The ids must be exactly the product's images,
    /// otherwise <see cref="Exceptions.ProductValidationException"/> with key <c>images</c>.
    /// Throws <see cref="Exceptions.ProductNotFoundException"/> for an unknown product.
    /// </summary>
    Task ExecuteAsync(Guid productId, ImmutableList<ProductImageOrderModel> images);
}

using BestSecret.Common.Exceptions;

namespace BestSecret.Products.Exceptions;

public sealed class ProductImageNotFoundException(Guid productId, Guid imageId)
    : NotFoundException($"Image {imageId} of product {productId} was not found.")
{
    public Guid ProductId { get; } = productId;

    public Guid ImageId { get; } = imageId;
}

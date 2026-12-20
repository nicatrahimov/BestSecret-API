using BestSecret.Common.Exceptions;

namespace BestSecret.Products.Exceptions;

public sealed class ProductNotFoundException(Guid productId)
    : NotFoundException($"Product {productId} was not found.")
{
    public Guid ProductId { get; } = productId;
}

using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Mappers;

internal interface ICartLineMapper
{
    CartLineResultModel ToResult(CartLineModel line, CartVariantRow row);

    CartLineResultModel NotFound(CartLineModel line);
}

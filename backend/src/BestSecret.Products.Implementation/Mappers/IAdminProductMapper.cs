using System.Collections.Immutable;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Mappers;

internal interface IAdminProductMapper
{
    AdminProductModel ToModel(
        AdminProductRow product,
        ImmutableList<ProductVariantRow> variants,
        ImmutableList<ProductImageModel> images,
        ImmutableList<Guid> categoryIds,
        ImmutableList<Guid> audienceIds);
}

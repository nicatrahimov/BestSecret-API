using System.Collections.Immutable;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Mappers;

internal interface IProductDetailMapper
{
    ProductDetailModel ToDetail(
        ProductDetailRow product,
        ImmutableList<ProductVariantRow> variants,
        ImmutableList<ProductImageModel> images,
        ImmutableList<ProductCategoryRefModel> categories,
        ImmutableList<string> audiences);
}

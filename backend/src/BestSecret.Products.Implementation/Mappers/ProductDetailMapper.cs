using System.Collections.Immutable;
using BestSecret.Common.Pricing;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Mappers;

internal sealed class ProductDetailMapper(IPriceCalculator priceCalculator) : IProductDetailMapper
{
    public ProductDetailModel ToDetail(
        ProductDetailRow product,
        ImmutableList<ProductVariantRow> variants,
        ImmutableList<ProductImageModel> images,
        ImmutableList<ProductCategoryRefModel> categories,
        ImmutableList<string> audiences)
    {
        return new ProductDetailModel(
            product.Id, product.SlugAz, product.SlugEn, product.Brand, product.NameAz, product.NameEn,
            product.DescriptionAz, product.DescriptionEn, product.IsFeatured, product.IsBestSeller, product.IsNew,
            variants.Select(v => new ProductVariantModel(
                v.Id, v.Volume, v.ColorAz, v.ColorEn, v.ColorCode, v.ColorHex, v.Price, v.SalePrice,
                priceCalculator.DiscountPercent(v.Price, v.SalePrice), v.InStock, v.IsDefault)).ToImmutableList(),
            images,
            categories,
            audiences);
    }
}

using System.Collections.Immutable;
using BestSecret.Common.Pricing;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Mappers;

internal sealed class AdminProductMapper(IPriceCalculator priceCalculator) : IAdminProductMapper
{
    public AdminProductModel ToModel(
        AdminProductRow product,
        ImmutableList<ProductVariantRow> variants,
        ImmutableList<ProductImageModel> images,
        ImmutableList<Guid> categoryIds,
        ImmutableList<Guid> audienceIds)
    {
        return new AdminProductModel(
            product.Id, product.Brand, product.NameAz, product.NameEn, product.SlugAz, product.SlugEn,
            product.DescriptionAz, product.DescriptionEn, product.IsActive, product.IsFeatured, product.IsBestSeller,
            product.IsNew, product.SortOrder, product.ExternalRef, categoryIds, audienceIds,
            variants.Select(v => new ProductVariantModel(
                v.Id, v.Volume, v.ColorAz, v.ColorEn, v.ColorCode, v.ColorHex, v.Price, v.SalePrice,
                priceCalculator.DiscountPercent(v.Price, v.SalePrice), v.InStock, v.IsDefault)).ToImmutableList(),
            images,
            product.UpdatedAt);
    }
}

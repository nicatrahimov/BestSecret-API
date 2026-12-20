using System.Collections.Immutable;
using BestSecret.Common.Pricing;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Mappers;

internal sealed class CatalogItemMapper(IPriceCalculator priceCalculator) : ICatalogItemMapper
{
    public CatalogItemModel? ToItem(CatalogItemRow row, ImmutableList<CatalogVariantRow> variants)
    {
        var chosen = variants.FirstOrDefault(v => v.IsDefault) ?? variants.FirstOrDefault();
        if (chosen is null)
        {
            return null;
        }

        var defaultVariant = new ProductVariantModel(
            chosen.Id, chosen.Volume, chosen.ColorAz, chosen.ColorEn, chosen.ColorCode, chosen.ColorHex,
            chosen.Price, chosen.SalePrice, priceCalculator.DiscountPercent(chosen.Price, chosen.SalePrice),
            chosen.InStock, chosen.IsDefault);
        var maxDiscount = variants.Max(v => priceCalculator.DiscountPercent(v.Price, v.SalePrice));

        return new CatalogItemModel(
            row.Id, row.SlugAz, row.SlugEn, row.Brand, row.NameAz, row.NameEn, row.ImageKey,
            row.IsFeatured, row.IsBestSeller, row.IsNew, row.InStock, row.VariantCount, maxDiscount, defaultVariant);
    }
}

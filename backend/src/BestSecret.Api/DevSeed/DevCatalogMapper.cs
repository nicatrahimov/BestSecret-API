using BestSecret.Api.DevSeed.Entries;
using BestSecret.Categories.Models;
using BestSecret.Products.Models;

namespace BestSecret.Api.DevSeed;

internal sealed class DevCatalogMapper : IDevCatalogMapper
{
    public CreateCategoryModel ToCategory(CategoryEntry entry, int position, IReadOnlyDictionary<string, Guid> categoryIds)
    {
        var parentId = entry.ParentKey is null ? (Guid?)null : categoryIds[entry.ParentKey];

        return new CreateCategoryModel(parentId, entry.NameAz, entry.NameEn, position + 1, true);
    }

    public SaveProductModel ToProduct(
        ProductEntry entry, int position, IReadOnlyDictionary<string, Guid> categoryIds, IReadOnlyDictionary<string, Guid> audienceIds)
    {
        return new SaveProductModel(
            entry.Brand, entry.NameAz, entry.NameEn, null, null,
            entry.DescriptionAz, entry.DescriptionEn,
            entry.IsActive ?? false, entry.IsFeatured, entry.IsBestSeller, entry.IsNew,
            position + 1, entry.ExternalRef,
            [.. entry.CategoryKeys.Select(key => categoryIds[key])],
            [.. entry.AudienceCodes.Select(code => audienceIds[code])],
            [.. entry.Variants.Select(v => new SaveVariantModel(
                null, v.Volume, v.ColorAz, v.ColorEn, v.ColorCode, v.ColorHex,
                v.Price, v.SalePrice, v.InStock, v.IsDefault))]);
    }
}

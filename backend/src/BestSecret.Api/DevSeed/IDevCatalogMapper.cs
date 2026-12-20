using BestSecret.Api.DevSeed.Entries;
using BestSecret.Categories.Models;
using BestSecret.Products.Models;

namespace BestSecret.Api.DevSeed;

internal interface IDevCatalogMapper
{
    /// <summary>Maps the category at <paramref name="position"/> (zero-based); its parent must already be in <paramref name="categoryIds"/>.</summary>
    CreateCategoryModel ToCategory(CategoryEntry entry, int position, IReadOnlyDictionary<string, Guid> categoryIds);

    /// <summary>Maps the product at <paramref name="position"/> (zero-based) resolving category keys and audience codes to ids.</summary>
    SaveProductModel ToProduct(
        ProductEntry entry, int position, IReadOnlyDictionary<string, Guid> categoryIds, IReadOnlyDictionary<string, Guid> audienceIds);
}

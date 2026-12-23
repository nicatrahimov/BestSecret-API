using System.Collections.Immutable;

namespace BestSecret.Products.Models;

public sealed record SaveProductModel(
    string Brand,
    string NameAz,
    string NameEn,
    string? SlugAz,
    string? SlugEn,
    string? DescriptionAz,
    string? DescriptionEn,
    bool IsActive,
    bool IsFeatured,
    bool IsBestSeller,
    bool IsNew,
    int SortOrder,
    string? ExternalRef,
    ImmutableList<Guid> CategoryIds,
    ImmutableList<Guid> AudienceIds,
    ImmutableList<SaveVariantModel> Variants)
{
    public bool AllowIncompleteImport { get; init; }

    public ImportedProductImages? ImportedImages { get; init; }
}

using System.Collections.Immutable;

namespace BestSecret.Products.Models;

public sealed record AdminProductModel(
    Guid Id,
    string Brand,
    string NameAz,
    string NameEn,
    string SlugAz,
    string SlugEn,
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
    ImmutableList<ProductVariantModel> Variants,
    ImmutableList<ProductImageModel> Images,
    DateTime UpdatedAt);

using System.Collections.Immutable;

namespace BestSecret.Products.Models;

public sealed record ProductDetailModel(
    Guid Id,
    string SlugAz,
    string SlugEn,
    string Brand,
    string NameAz,
    string NameEn,
    string? DescriptionAz,
    string? DescriptionEn,
    bool IsFeatured,
    bool IsBestSeller,
    bool IsNew,
    ImmutableList<ProductVariantModel> Variants,
    ImmutableList<ProductImageModel> Images,
    ImmutableList<ProductCategoryRefModel> Categories,
    ImmutableList<string> AudienceCodes);

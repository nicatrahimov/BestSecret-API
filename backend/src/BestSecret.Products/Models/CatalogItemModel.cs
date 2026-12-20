namespace BestSecret.Products.Models;

public sealed record CatalogItemModel(
    Guid Id,
    string SlugAz,
    string SlugEn,
    string Brand,
    string NameAz,
    string NameEn,
    string? ImageKey,
    bool IsFeatured,
    bool IsBestSeller,
    bool IsNew,
    bool InStock,
    int VariantCount,
    int MaxDiscountPercent,
    ProductVariantModel DefaultVariant);

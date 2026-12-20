namespace BestSecret.Products.Models;

public sealed record AdminProductListItemModel(
    Guid Id,
    string Brand,
    string NameAz,
    string NameEn,
    string SlugAz,
    string SlugEn,
    string? ImageKey,
    bool IsActive,
    bool IsFeatured,
    bool IsBestSeller,
    bool IsNew,
    int VariantCount,
    decimal Price,
    decimal? SalePrice,
    bool InStock,
    bool NeedsAttention,
    DateTime UpdatedAt);

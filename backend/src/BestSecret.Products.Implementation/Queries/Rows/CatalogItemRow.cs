namespace BestSecret.Products.Implementation.Queries.Rows;

internal sealed record CatalogItemRow(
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
    int VariantCount);

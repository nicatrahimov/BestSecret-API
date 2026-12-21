namespace BestSecret.Products.Implementation.Queries.Rows;

internal sealed record AdminProductRow(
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
    DateTime UpdatedAt);

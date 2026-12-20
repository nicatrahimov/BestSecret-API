namespace BestSecret.Products.Implementation.Queries.Rows;

internal sealed record ProductDetailRow(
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
    bool IsNew);

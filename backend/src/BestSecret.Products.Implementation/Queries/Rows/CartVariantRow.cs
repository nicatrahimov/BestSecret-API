namespace BestSecret.Products.Implementation.Queries.Rows;

internal sealed record CartVariantRow(
    Guid VariantId,
    Guid ProductId,
    string SlugAz,
    string SlugEn,
    string Brand,
    string NameAz,
    string NameEn,
    string? ImageKey,
    string? Volume,
    string? ColorAz,
    string? ColorEn,
    string? ColorCode,
    decimal Price,
    decimal? SalePrice,
    bool InStock);

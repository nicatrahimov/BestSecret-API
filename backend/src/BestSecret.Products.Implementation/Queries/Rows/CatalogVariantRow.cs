namespace BestSecret.Products.Implementation.Queries.Rows;

internal sealed record CatalogVariantRow(
    Guid ProductId,
    Guid Id,
    string? Volume,
    string? ColorAz,
    string? ColorEn,
    string? ColorCode,
    string? ColorHex,
    decimal Price,
    decimal? SalePrice,
    bool InStock,
    bool IsDefault);

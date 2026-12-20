namespace BestSecret.Products.Models;

public sealed record SaveVariantModel(
    Guid? Id,
    string? Volume,
    string? ColorAz,
    string? ColorEn,
    string? ColorCode,
    string? ColorHex,
    decimal Price,
    decimal? SalePrice,
    bool InStock,
    bool IsDefault);

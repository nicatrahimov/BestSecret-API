namespace BestSecret.Products.Models;

public sealed record ProductVariantModel(
    Guid Id,
    string? Volume,
    string? ColorAz,
    string? ColorEn,
    string? ColorCode,
    string? ColorHex,
    decimal Price,
    decimal? SalePrice,
    int DiscountPercent,
    bool InStock,
    bool IsDefault);

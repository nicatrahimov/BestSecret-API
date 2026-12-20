namespace BestSecret.Products.Models;

public sealed record CartLineResultModel(
    Guid VariantId,
    int Quantity,
    CartLineStatus Status,
    Guid? ProductId,
    string? SlugAz,
    string? SlugEn,
    string? Brand,
    string? NameAz,
    string? NameEn,
    string? ImageKey,
    string? Volume,
    string? ColorAz,
    string? ColorEn,
    string? ColorCode,
    decimal? Price,
    decimal? SalePrice,
    int DiscountPercent,
    decimal LineTotal);

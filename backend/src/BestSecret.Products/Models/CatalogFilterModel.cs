namespace BestSecret.Products.Models;

public sealed record CatalogFilterModel(
    string? Audience,
    string? Category,
    string? Query,
    bool OnSale,
    bool Featured,
    bool BestSeller,
    bool IsNew,
    CatalogSort Sort,
    string Lang,
    int Page,
    int PageSize);

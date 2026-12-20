namespace BestSecret.Products.Models;

public sealed record AdminProductFilterModel(
    string? Query,
    AdminProductStatus Status,
    Guid? CategoryId,
    string? AudienceCode,
    int Page,
    int PageSize);

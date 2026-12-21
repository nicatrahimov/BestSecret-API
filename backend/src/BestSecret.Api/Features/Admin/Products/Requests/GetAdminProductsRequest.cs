using BestSecret.Products.Models;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Products.Requests;

public sealed class GetAdminProductsRequest
{
    private const int DefaultPageSize = 25;
    private const int MaxPageSize = 100;

    [FromQuery(Name = "q")] public string? Q { get; init; }

    // Enum binding is case-insensitive, so `status=needsAttention` binds; an unknown value is a 400.
    [FromQuery(Name = "status")] public AdminProductStatus? Status { get; init; }

    [FromQuery(Name = "categoryId")] public Guid? CategoryId { get; init; }

    [FromQuery(Name = "audience")] public string? Audience { get; init; }

    [FromQuery(Name = "page")] public int? Page { get; init; }

    [FromQuery(Name = "pageSize")] public int? PageSize { get; init; }

    public AdminProductFilterModel ToFilter() => new(
        Q,
        Status ?? AdminProductStatus.All,
        CategoryId,
        Audience,
        Math.Max(1, Page ?? 1),
        Math.Clamp(PageSize ?? DefaultPageSize, 1, MaxPageSize));
}

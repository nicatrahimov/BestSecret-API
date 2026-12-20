using BestSecret.Products.Models;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Products.Requests;

public sealed class GetProductsRequest
{
    private const int DefaultPageSize = 24;
    private const int MaxPageSize = 60;

    [FromQuery(Name = "audience")] public string? Audience { get; init; }

    [FromQuery(Name = "category")] public string? Category { get; init; }

    [FromQuery(Name = "q")] public string? Q { get; init; }

    [FromQuery(Name = "onSale")] public bool OnSale { get; init; }

    [FromQuery(Name = "featured")] public bool Featured { get; init; }

    [FromQuery(Name = "bestSeller")] public bool BestSeller { get; init; }

    [FromQuery(Name = "isNew")] public bool IsNew { get; init; }

    // Kept as text so an unknown value falls back to Recommended instead of failing model binding.
    [FromQuery(Name = "sort")] public string? Sort { get; init; }

    [FromQuery(Name = "lang")] public string? Lang { get; init; }

    [FromQuery(Name = "page")] public int? Page { get; init; }

    [FromQuery(Name = "pageSize")] public int? PageSize { get; init; }

    public CatalogFilterModel ToFilter() => new(
        Audience,
        Category,
        Q,
        OnSale,
        Featured,
        BestSeller,
        IsNew,
        Enum.TryParse<CatalogSort>(Sort, ignoreCase: true, out var sort) && Enum.IsDefined(sort) ? sort : CatalogSort.Recommended,
        string.Equals(Lang, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "az",
        Math.Max(1, Page ?? 1),
        Math.Clamp(PageSize ?? DefaultPageSize, 1, MaxPageSize));
}

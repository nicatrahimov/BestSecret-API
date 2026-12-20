using System.Collections.Immutable;

namespace BestSecret.Products.Models;

public sealed record CatalogPageModel(ImmutableList<CatalogItemModel> Items, int Page, int PageSize, int TotalCount);

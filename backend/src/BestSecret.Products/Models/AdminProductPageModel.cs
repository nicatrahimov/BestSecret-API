using System.Collections.Immutable;

namespace BestSecret.Products.Models;

public sealed record AdminProductPageModel(ImmutableList<AdminProductListItemModel> Items, int Page, int PageSize, int TotalCount);

using System.Collections.Immutable;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Mappers;

internal interface ICatalogItemMapper
{
    CatalogItemModel? ToItem(CatalogItemRow row, ImmutableList<CatalogVariantRow> variants);
}

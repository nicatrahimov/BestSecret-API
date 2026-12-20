using System.Collections.Immutable;

namespace BestSecret.Api.DevSeed.Entries;

internal sealed record CatalogFile(ImmutableList<CategoryEntry> Categories, ImmutableList<ProductEntry> Products);

using System.Collections.Immutable;
using BestSecret.Api.DevSeed.Entries;

namespace BestSecret.Api.Features.Import;

internal sealed record ImportInput(CatalogFile Catalog, ImmutableList<ImportItemResult> Errors);

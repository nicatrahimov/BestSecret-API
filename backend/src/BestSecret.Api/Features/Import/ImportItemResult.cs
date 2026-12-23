using System.Collections.Immutable;

namespace BestSecret.Api.Features.Import;

internal sealed record ImportItemResult(string Kind, string Key, string Status, bool Inactive, ImmutableList<string> Messages);

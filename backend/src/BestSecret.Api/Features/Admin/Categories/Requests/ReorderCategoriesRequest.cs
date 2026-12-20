using System.Collections.Immutable;

namespace BestSecret.Api.Features.Admin.Categories.Requests;

public sealed record ReorderCategoriesRequest
{
    /// <summary>Null reorders the top-level categories.</summary>
    public Guid? ParentId { get; init; }

    public List<Guid>? OrderedIds { get; init; }

    public ImmutableList<Guid> ToOrderedIds() => [.. OrderedIds ?? []];
}

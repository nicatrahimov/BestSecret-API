using System.Collections.Immutable;

namespace BestSecret.Categories.Implementation.Builders;

internal sealed class TreeAssembler : ITreeAssembler
{
    public ImmutableList<TNode> Assemble<TRow, TNode>(
        IEnumerable<TRow> rows,
        Func<TRow, Guid> idOf,
        Func<TRow, Guid?> parentIdOf,
        Func<TRow, ImmutableList<TNode>, TNode> createNode)
    {
        var byParent = rows.ToLookup(parentIdOf);

        return BuildLevel(null);

        ImmutableList<TNode> BuildLevel(Guid? parentId) =>
            byParent[parentId]
                .Select(r => createNode(r, BuildLevel(idOf(r))))
                .ToImmutableList();
    }
}

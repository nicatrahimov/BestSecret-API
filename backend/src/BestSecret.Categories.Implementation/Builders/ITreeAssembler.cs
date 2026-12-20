using System.Collections.Immutable;

namespace BestSecret.Categories.Implementation.Builders;

internal interface ITreeAssembler
{
    /// <summary>
    /// Nests flat rows into a tree. Roots are rows without a parent; siblings keep the row order;
    /// rows whose parent is not among the rows are left out.
    /// </summary>
    ImmutableList<TNode> Assemble<TRow, TNode>(
        IEnumerable<TRow> rows,
        Func<TRow, Guid> idOf,
        Func<TRow, Guid?> parentIdOf,
        Func<TRow, ImmutableList<TNode>, TNode> createNode);
}

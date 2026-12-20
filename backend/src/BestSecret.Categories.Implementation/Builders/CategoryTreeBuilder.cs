using System.Collections.Immutable;
using BestSecret.Categories.Implementation.Queries.Rows;
using BestSecret.Categories.Models;

namespace BestSecret.Categories.Implementation.Builders;

internal sealed class CategoryTreeBuilder : ICategoryTreeBuilder
{
    public ImmutableList<CategoryNodeModel> Build(IEnumerable<CategoryRow> rows)
    {
        var byParent = rows.ToLookup(r => r.ParentId);

        // Roots are rows without a parent; children of inactive parents are never reached
        // because inactive rows are not selected and the walk starts from the roots.
        return BuildLevel(null);

        ImmutableList<CategoryNodeModel> BuildLevel(Guid? parentId) =>
            byParent[parentId]
                .Select(r => new CategoryNodeModel(
                    r.Id, r.NameAz, r.NameEn, r.SlugAz, r.SlugEn, r.ImageKey, r.ProductCount, BuildLevel(r.Id)))
                .ToImmutableList();
    }
}

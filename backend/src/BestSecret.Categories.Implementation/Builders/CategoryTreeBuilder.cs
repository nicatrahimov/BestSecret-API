using System.Collections.Immutable;
using BestSecret.Categories.Implementation.Queries.Rows;
using BestSecret.Categories.Models;

namespace BestSecret.Categories.Implementation.Builders;

internal sealed class CategoryTreeBuilder(ITreeAssembler assembler) : ICategoryTreeBuilder
{
    public ImmutableList<CategoryNodeModel> Build(IEnumerable<CategoryRow> rows) =>
        assembler.Assemble<CategoryRow, CategoryNodeModel>(
            rows,
            r => r.Id,
            r => r.ParentId,
            (r, children) => new CategoryNodeModel(
                r.Id, r.NameAz, r.NameEn, r.SlugAz, r.SlugEn, r.ImageKey, r.ProductCount, children));
}

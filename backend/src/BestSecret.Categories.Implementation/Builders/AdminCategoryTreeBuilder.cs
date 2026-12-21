using System.Collections.Immutable;
using BestSecret.Categories.Implementation.Queries.Rows;
using BestSecret.Categories.Models;

namespace BestSecret.Categories.Implementation.Builders;

internal sealed class AdminCategoryTreeBuilder(ITreeAssembler assembler) : IAdminCategoryTreeBuilder
{
    public ImmutableList<AdminCategoryNodeModel> Build(IEnumerable<AdminCategoryRow> rows) =>
        assembler.Assemble<AdminCategoryRow, AdminCategoryNodeModel>(
            rows,
            r => r.Id,
            r => r.ParentId,
            (r, children) => new AdminCategoryNodeModel(
                r.Id, r.ParentId, r.NameAz, r.NameEn, r.SlugAz, r.SlugEn, r.ImageKey, r.IsActive, r.SortOrder, r.ProductCount, children));
}

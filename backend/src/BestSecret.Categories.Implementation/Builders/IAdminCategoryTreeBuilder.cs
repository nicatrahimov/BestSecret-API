using System.Collections.Immutable;
using BestSecret.Categories.Implementation.Queries.Rows;
using BestSecret.Categories.Models;

namespace BestSecret.Categories.Implementation.Builders;

internal interface IAdminCategoryTreeBuilder
{
    ImmutableList<AdminCategoryNodeModel> Build(IEnumerable<AdminCategoryRow> rows);
}

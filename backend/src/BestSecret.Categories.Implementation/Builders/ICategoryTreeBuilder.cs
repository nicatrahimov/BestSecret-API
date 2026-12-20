using System.Collections.Immutable;
using BestSecret.Categories.Implementation.Queries.Rows;
using BestSecret.Categories.Models;

namespace BestSecret.Categories.Implementation.Builders;

internal interface ICategoryTreeBuilder
{
    ImmutableList<CategoryNodeModel> Build(IEnumerable<CategoryRow> rows);
}

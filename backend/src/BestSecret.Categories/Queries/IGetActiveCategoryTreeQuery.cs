using System.Collections.Immutable;
using BestSecret.Categories.Models;

namespace BestSecret.Categories.Queries;

public interface IGetActiveCategoryTreeQuery
{
    Task<ImmutableList<CategoryNodeModel>> QueryAsync();
}

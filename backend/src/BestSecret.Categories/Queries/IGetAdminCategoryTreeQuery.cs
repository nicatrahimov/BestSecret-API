using System.Collections.Immutable;
using BestSecret.Categories.Models;

namespace BestSecret.Categories.Queries;

public interface IGetAdminCategoryTreeQuery
{
    /// <summary>Every category, active or not, ordered by sort order; counts include inactive products.</summary>
    Task<ImmutableList<AdminCategoryNodeModel>> QueryAsync();
}

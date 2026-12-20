using BestSecret.Categories.Models;

namespace BestSecret.Categories.Queries;

public interface IGetAdminCategoryQuery
{
    /// <summary>The category, active or not. Returns null when the id is unknown.</summary>
    Task<AdminCategoryModel?> QueryAsync(Guid id);
}

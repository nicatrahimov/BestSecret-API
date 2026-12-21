using BestSecret.Products.Models;

namespace BestSecret.Products.Queries;

public interface IGetAdminProductPageQuery
{
    /// <summary>One page of all products, active or not, newest change first.</summary>
    Task<AdminProductPageModel> QueryAsync(AdminProductFilterModel filter);
}

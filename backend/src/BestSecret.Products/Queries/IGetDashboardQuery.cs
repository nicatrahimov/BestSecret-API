using BestSecret.Products.Models;

namespace BestSecret.Products.Queries;

public interface IGetDashboardQuery
{
    Task<DashboardModel> QueryAsync();
}

using BestSecret.Settings.Models;

namespace BestSecret.Settings.Queries;

public interface IGetAdminBannerQuery
{
    Task<AdminBannerModel?> QueryAsync(Guid id);
}

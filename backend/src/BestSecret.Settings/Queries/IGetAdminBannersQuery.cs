using System.Collections.Immutable;
using BestSecret.Settings.Models;

namespace BestSecret.Settings.Queries;

public interface IGetAdminBannersQuery
{
    Task<ImmutableList<AdminBannerModel>> QueryAsync();
}

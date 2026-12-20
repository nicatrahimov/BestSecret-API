using System.Collections.Immutable;
using BestSecret.Settings.Models;

namespace BestSecret.Settings.Queries;

public interface IGetActiveBannersQuery
{
    Task<ImmutableList<BannerModel>> QueryAsync();
}

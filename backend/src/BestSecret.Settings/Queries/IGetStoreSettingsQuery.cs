using BestSecret.Settings.Models;

namespace BestSecret.Settings.Queries;

public interface IGetStoreSettingsQuery
{
    Task<StoreSettingsModel?> QueryAsync();
}

using BestSecret.Settings.Queries;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Store;

[ApiController]
public sealed class StoreController(
    IGetStoreSettingsQuery getStoreSettingsQuery,
    IGetActiveBannersQuery getActiveBannersQuery) : ControllerBase
{
    [HttpGet("api/v1/settings")]
    public async Task<IActionResult> GetSettings()
    {
        var settings = await getStoreSettingsQuery.QueryAsync();

        return settings is null ? NotFound() : Ok(settings);
    }

    [HttpGet("api/v1/banners")]
    public async Task<IActionResult> GetBanners() => Ok(await getActiveBannersQuery.QueryAsync());
}

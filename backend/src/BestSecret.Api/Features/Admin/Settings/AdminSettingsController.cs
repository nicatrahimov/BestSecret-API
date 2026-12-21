using BestSecret.Api.Features.Admin.Settings.Requests;
using BestSecret.Settings.Commands;
using BestSecret.Settings.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Settings;

[ApiController]
[Authorize]
public sealed class AdminSettingsController(
    IGetStoreSettingsQuery getStoreSettingsQuery,
    IUpdateStoreSettingsCommand updateStoreSettingsCommand) : ControllerBase
{
    [HttpGet("api/v1/admin/settings")]
    public async Task<IActionResult> Get()
    {
        var settings = await getStoreSettingsQuery.QueryAsync();

        return settings is null ? NotFound() : Ok(settings);
    }

    [HttpPut("api/v1/admin/settings")]
    public async Task<IActionResult> Update([FromBody] UpdateStoreSettingsRequest request)
    {
        await updateStoreSettingsCommand.ExecuteAsync(request.ToModel());

        return NoContent();
    }
}

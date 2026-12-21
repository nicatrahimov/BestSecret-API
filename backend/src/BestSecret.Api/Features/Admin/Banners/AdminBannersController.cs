using BestSecret.Api.Features.Admin.Banners.Requests;
using BestSecret.Api.Features.Admin.Banners.Responses;
using BestSecret.Api.Features.Admin.Shared;
using BestSecret.Api.Features.Admin.Shared.Filters;
using BestSecret.Api.Features.Admin.Shared.Requests;
using BestSecret.Settings.Commands;
using BestSecret.Settings.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Banners;

[ApiController]
[Authorize]
public sealed class AdminBannersController(
    IGetAdminBannersQuery getBannersQuery,
    IGetAdminBannerQuery getBannerQuery,
    ISaveBannerCommand saveBannerCommand,
    IDeleteBannerCommand deleteBannerCommand,
    ISetBannerImageCommand setBannerImageCommand) : ControllerBase
{
    [HttpGet("api/v1/admin/banners")]
    public async Task<IActionResult> GetAll() => Ok(await getBannersQuery.QueryAsync());

    [HttpGet("api/v1/admin/banners/{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var banner = await getBannerQuery.QueryAsync(id);

        return banner is null ? NotFound() : Ok(banner);
    }

    [HttpPost("api/v1/admin/banners")]
    public async Task<IActionResult> Create([FromBody] SaveBannerRequest request)
    {
        var id = await saveBannerCommand.ExecuteAsync(null, request.ToModel());
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    [HttpDelete("api/v1/admin/banners/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await deleteBannerCommand.ExecuteAsync(id);
        return NoContent();
    }

    [HttpPut("api/v1/admin/banners/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveBannerRequest request)
    {
        await saveBannerCommand.ExecuteAsync(id, request.ToModel());

        return NoContent();
    }

    [HttpPost("api/v1/admin/banners/{id:guid}/image")]
    [ImageErrorKey("file")]
    [RequestSizeLimit(UploadLimits.SingleFileRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimits.SingleFileRequestBytes)]
    public async Task<IActionResult> SetImage(Guid id, [FromForm] UploadImageRequest request)
    {
        await using var stream = request.OpenStream();

        return Ok(new BannerImageResponse(await setBannerImageCommand.ExecuteAsync(id, stream)));
    }
}

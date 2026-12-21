using BestSecret.Api.Features.Admin.Audiences.Requests;
using BestSecret.Api.Features.Admin.Audiences.Responses;
using BestSecret.Api.Features.Admin.Shared;
using BestSecret.Api.Features.Admin.Shared.Filters;
using BestSecret.Api.Features.Admin.Shared.Requests;
using BestSecret.Audiences.Commands;
using BestSecret.Audiences.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Audiences;

[ApiController]
[Authorize]
public sealed class AdminAudiencesController(
    IGetAudiencesQuery getAudiencesQuery,
    IGetAudienceQuery getAudienceQuery,
    IUpdateAudienceCommand updateAudienceCommand,
    ISetAudienceImageCommand setAudienceImageCommand) : ControllerBase
{
    [HttpGet("api/v1/admin/audiences")]
    public async Task<IActionResult> GetAll() => Ok(await getAudiencesQuery.QueryAsync());

    [HttpGet("api/v1/admin/audiences/{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var audience = await getAudienceQuery.QueryAsync(id);

        return audience is null ? NotFound() : Ok(audience);
    }

    [HttpPut("api/v1/admin/audiences/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAudienceRequest request)
    {
        await updateAudienceCommand.ExecuteAsync(id, request.ToModel());

        return NoContent();
    }

    [HttpPost("api/v1/admin/audiences/{id:guid}/image")]
    [ImageErrorKey("file")]
    [RequestSizeLimit(UploadLimits.SingleFileRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimits.SingleFileRequestBytes)]
    public async Task<IActionResult> SetImage(Guid id, [FromForm] UploadImageRequest request)
    {
        await using var stream = request.OpenStream();

        return Ok(new AudienceImageResponse(await setAudienceImageCommand.ExecuteAsync(id, stream)));
    }
}

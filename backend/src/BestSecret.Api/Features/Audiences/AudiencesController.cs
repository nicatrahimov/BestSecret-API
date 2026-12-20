using BestSecret.Audiences.Queries;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Audiences;

[ApiController]
public sealed class AudiencesController(IGetAudiencesQuery getAudiencesQuery) : ControllerBase
{
    [HttpGet("api/v1/audiences")]
    public async Task<IActionResult> GetAll() => Ok(await getAudiencesQuery.QueryAsync());
}

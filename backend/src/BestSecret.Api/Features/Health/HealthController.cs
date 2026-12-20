using BestSecret.Sql.Queries;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Health;

[ApiController]
public sealed class HealthController(IBestSecretSingleOrDefaultQuery<int> query) : ControllerBase
{
    [HttpGet("api/health")]
    public async Task<IActionResult> Get()
    {
        try
        {
            await query.QueryAsync("SELECT 1");
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = "degraded", database = "unavailable" });
        }

        return Ok(new { status = "ok", database = "ok" });
    }
}

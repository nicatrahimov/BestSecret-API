using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Health;

[ApiController]
public sealed class HealthController : ControllerBase
{
    [HttpGet("api/health")]
    public IActionResult Get() => Ok(new { status = "ok" });
}

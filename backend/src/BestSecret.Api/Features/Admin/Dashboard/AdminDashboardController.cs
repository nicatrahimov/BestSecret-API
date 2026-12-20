using BestSecret.Products.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Dashboard;

[ApiController]
[Authorize]
public sealed class AdminDashboardController(IGetDashboardQuery getDashboardQuery) : ControllerBase
{
    [HttpGet("api/v1/admin/dashboard")]
    public async Task<IActionResult> Get() => Ok(await getDashboardQuery.QueryAsync());
}

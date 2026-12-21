using BestSecret.Admins.Commands;
using BestSecret.Admins.Models;
using BestSecret.Admins.Queries;
using BestSecret.Api.Features.Admin.Users.Requests;
using BestSecret.Api.Features.Admin.Users.Responses;
using BestSecret.Api.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BestSecret.Api.Features.Admin.Users;

[ApiController]
[Authorize]
public sealed class AdminUsersController(
    IGetAdminUsersQuery getAdminUsersQuery,
    ICreateAdminUserCommand createAdminUserCommand,
    IDeleteAdminUserCommand deleteAdminUserCommand,
    ISetAdminPasswordCommand setAdminPasswordCommand,
    ICurrentAdmin currentAdmin) : ControllerBase
{
    [HttpGet("api/v1/admin/users")]
    public async Task<IActionResult> List() => Ok(await getAdminUsersQuery.QueryAsync());

    [HttpPost("api/v1/admin/users")]
    public async Task<IActionResult> Create([FromBody] CreateAdminUserRequest request)
    {
        var id = await createAdminUserCommand.ExecuteAsync(new CreateAdminUserModel(request.Username, request.Password));

        return StatusCode(StatusCodes.Status201Created, new CreatedAdminUserResponse(id));
    }

    [HttpDelete("api/v1/admin/users/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await deleteAdminUserCommand.ExecuteAsync(id, currentAdmin.Id);

        return NoContent();
    }

    [HttpPut("api/v1/admin/users/{id:guid}/password")]
    public async Task<IActionResult> SetPassword(Guid id, [FromBody] SetAdminPasswordRequest request)
    {
        await setAdminPasswordCommand.ExecuteAsync(id, request.Password);

        return NoContent();
    }
}

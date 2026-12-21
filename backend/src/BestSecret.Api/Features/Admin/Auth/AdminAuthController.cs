using BestSecret.Admins.Commands;
using BestSecret.Admins.Models;
using BestSecret.Api.Features.Admin.Auth.Requests;
using BestSecret.Api.Features.Admin.Auth.Responses;
using BestSecret.Api.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BestSecret.Api.Features.Admin.Auth;

[ApiController]
[Authorize]
public sealed class AdminAuthController(
    IAuthenticateAdminCommand authenticateAdminCommand,
    IChangeOwnPasswordCommand changeOwnPasswordCommand,
    IAdminTokenIssuer tokenIssuer,
    IAdminCookieWriter cookieWriter,
    ICurrentAdmin currentAdmin) : ControllerBase
{
    [HttpPost("api/v1/admin/auth/login")]
    [AllowAnonymous]
    [EnableRateLimiting(AdminAuthConstants.LoginRateLimitPolicy)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var admin = await authenticateAdminCommand.ExecuteAsync(request.Username, request.Password);
        if (admin is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized",
                detail: "Invalid username or password.");
        }

        cookieWriter.Write(Response, tokenIssuer.Issue(admin));

        return Ok(new AdminIdentityResponse(admin.Id, admin.Username));
    }

    [HttpPost("api/v1/admin/auth/logout")]
    public IActionResult Logout()
    {
        cookieWriter.Clear(Response);

        return NoContent();
    }

    [HttpGet("api/v1/admin/auth/me")]
    public IActionResult Me() => Ok(new AdminIdentityResponse(currentAdmin.Id, currentAdmin.Username));

    [HttpPut("api/v1/admin/auth/password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangeOwnPasswordRequest request)
    {
        var changedAt = await changeOwnPasswordCommand.ExecuteAsync(currentAdmin.Id, request.CurrentPassword, request.NewPassword);

        // Sessions older than the password change are rejected, so the caller needs a freshly issued cookie.
        var admin = new AdminUserModel(currentAdmin.Id, currentAdmin.Username, default, null) { PasswordChangedAt = changedAt };
        cookieWriter.Write(Response, tokenIssuer.Issue(admin));

        return NoContent();
    }
}

using BestSecret.Admins.Models;

namespace BestSecret.Admins.Commands;

public interface IAuthenticateAdminCommand
{
    /// <summary>Null for an unknown user or a wrong password. Sets <c>last_login_at</c> on success.</summary>
    Task<AdminUserModel?> ExecuteAsync(string username, string password);
}

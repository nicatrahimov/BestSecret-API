using BestSecret.Admins.Models;

namespace BestSecret.Api.Infrastructure.Auth;

public interface IAdminTokenIssuer
{
    string Issue(AdminUserModel admin);
}

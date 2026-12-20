using BestSecret.Admins.Models;

namespace BestSecret.Admins.Queries;

public interface IGetAdminSessionQuery
{
    Task<AdminSessionModel?> QueryAsync(Guid adminId);
}

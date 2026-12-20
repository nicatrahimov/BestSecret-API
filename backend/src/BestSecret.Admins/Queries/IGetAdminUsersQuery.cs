using System.Collections.Immutable;
using BestSecret.Admins.Models;

namespace BestSecret.Admins.Queries;

public interface IGetAdminUsersQuery
{
    /// <summary>All admins ordered by lower-cased username.</summary>
    Task<ImmutableList<AdminUserModel>> QueryAsync();
}

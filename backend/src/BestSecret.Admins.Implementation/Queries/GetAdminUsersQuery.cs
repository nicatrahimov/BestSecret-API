using System.Collections.Immutable;
using BestSecret.Admins.Models;
using BestSecret.Admins.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Admins.Implementation.Queries;

internal sealed class GetAdminUsersQuery(IBestSecretQuery<AdminUserModel> query) : IGetAdminUsersQuery
{
    private const string Sql = """
        SELECT a.id AS "Id",
               a.username AS "Username",
               a.created_at AS "CreatedAt",
               a.last_login_at AS "LastLoginAt"
        FROM admin_users a
        ORDER BY lower(a.username)
        """;

    public Task<ImmutableList<AdminUserModel>> QueryAsync() => query.QueryAsync(Sql);
}

using BestSecret.Admins.Models;
using BestSecret.Admins.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Admins.Implementation.Queries;

internal sealed class GetAdminSessionQuery(IBestSecretSingleOrDefaultQuery<AdminSessionModel> query) : IGetAdminSessionQuery
{
    private const string Sql = """
        SELECT a.id AS "Id",
               a.username AS "Username",
               a.password_changed_at AS "PasswordChangedAt"
        FROM admin_users a
        WHERE a.id = @adminId
        """;

    public Task<AdminSessionModel?> QueryAsync(Guid adminId) => query.QueryAsync(Sql, new { adminId });
}

using BestSecret.Admins.Commands;
using BestSecret.Admins.Implementation.Commands.Rows;
using BestSecret.Admins.Implementation.Passwords;
using BestSecret.Admins.Models;
using BestSecret.Sql.Transactions;

namespace BestSecret.Admins.Implementation.Commands;

internal sealed class AuthenticateAdminCommand(
    IBestSecretTransactionFactory transactionFactory,
    IAdminPasswordHasher hasher) : IAuthenticateAdminCommand
{
    // Hash of a random password nobody knows. Verified for unknown usernames so the timing does not reveal them.
    private const string DummyHash = "AQAAAAIAAYagAAAAEEzmuJym577wZbuRWsrnG0WS8Q9bmzZwzWAuCXcz4D8BVsj9hv3SPgG3iVLC6PKR3Q==";

    private const string FindSql = """
        SELECT a.id AS "Id",
               a.username AS "Username",
               a.password_hash AS "PasswordHash",
               a.created_at AS "CreatedAt",
               a.last_login_at AS "LastLoginAt", a.password_changed_at AS "PasswordChangedAt"
        FROM admin_users a
        WHERE lower(username) = lower(@username)
        """;

    private const string LastLoginSql = """
        UPDATE admin_users SET last_login_at = now() WHERE id = @id AND password_hash = @verifiedHash AND password_changed_at = @version
        """;

    public async Task<AdminUserModel?> ExecuteAsync(string username, string password)
    {
        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(password);

        await using var transaction = await transactionFactory.BeginAsync();

        var row = await transaction.QuerySingleOrDefaultAsync<AdminCredentialRow>(FindSql, new { username });
        if (row is null)
        {
            hasher.Verify(DummyHash, password);
            return null;
        }

        if (!hasher.Verify(row.PasswordHash, password))
        {
            return null;
        }

        var updated = await transaction.ExecuteAsync(LastLoginSql, new { id = row.Id, verifiedHash = row.PasswordHash, version = row.PasswordChangedAt });
        if (updated != 1)
        {
            return null;
        }

        await transaction.CommitAsync();

        return new AdminUserModel(row.Id, row.Username, row.CreatedAt, row.LastLoginAt) { PasswordChangedAt = row.PasswordChangedAt };
    }
}

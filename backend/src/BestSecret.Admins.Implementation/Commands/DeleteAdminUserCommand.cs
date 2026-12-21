using BestSecret.Admins.Commands;
using BestSecret.Admins.Exceptions;
using BestSecret.Sql.Transactions;

namespace BestSecret.Admins.Implementation.Commands;

internal sealed class DeleteAdminUserCommand(IBestSecretTransactionFactory transactionFactory) : IDeleteAdminUserCommand
{
    // Self-conflicting, so concurrent deletes run one after the other; plain reads are not blocked.
    // Without it two crossed deletes both count 2 admins at READ COMMITTED and remove every admin.
    private const string LockSql = """
        LOCK TABLE admin_users IN SHARE ROW EXCLUSIVE MODE
        """;

    private const string ExistsSql = """
        SELECT EXISTS (SELECT 1 FROM admin_users WHERE id = @adminId)
        """;

    private const string CountSql = """
        SELECT count(*)::int FROM admin_users
        """;

    private const string DeleteSql = """
        DELETE FROM admin_users WHERE id = @adminId
        """;

    public async Task ExecuteAsync(Guid adminId, Guid currentAdminId)
    {
        await using var transaction = await transactionFactory.BeginAsync();

        await transaction.ExecuteAsync(LockSql);

        if (!await transaction.QuerySingleOrDefaultAsync<bool>(ExistsSql, new { adminId }))
        {
            throw new AdminNotFoundException(adminId);
        }

        if (adminId == currentAdminId)
        {
            throw new AdminConflictException("You cannot delete your own account.");
        }

        if (await transaction.QuerySingleOrDefaultAsync<int>(CountSql) <= 1)
        {
            throw new AdminConflictException("The last admin cannot be deleted.");
        }

        await transaction.ExecuteAsync(DeleteSql, new { adminId });
        await transaction.CommitAsync();
    }
}

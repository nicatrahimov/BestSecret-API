using BestSecret.Admins.Commands;
using BestSecret.Admins.Exceptions;
using BestSecret.Admins.Implementation.Passwords;
using BestSecret.Admins.Implementation.Validators;
using BestSecret.Sql.Transactions;

namespace BestSecret.Admins.Implementation.Commands;

internal sealed class ChangeOwnPasswordCommand(
    IBestSecretTransactionFactory transactionFactory,
    IAdminUserValidator validator,
    IAdminPasswordHasher hasher,
    TimeProvider timeProvider) : IChangeOwnPasswordCommand
{
    private const string HashSql = """
        SELECT password_hash FROM admin_users WHERE id = @adminId
        """;

    private const string UpdateSql = """
        UPDATE admin_users
        SET password_hash = @passwordHash, password_changed_at = @changedAt
        WHERE id = @adminId
        """;

    public async Task ExecuteAsync(Guid adminId, string currentPassword, string newPassword)
    {
        var errors = validator.ValidatePassword(newPassword, "newPassword");
        if (errors.Count > 0)
        {
            throw new AdminValidationException(errors);
        }

        await using var transaction = await transactionFactory.BeginAsync();

        var currentHash = await transaction.QuerySingleOrDefaultAsync<string>(HashSql, new { adminId })
            ?? throw new AdminNotFoundException(adminId);

        if (!hasher.Verify(currentHash, currentPassword))
        {
            throw new AdminValidationException(new Dictionary<string, string[]>
            {
                ["currentPassword"] = ["Current password is incorrect."]
            });
        }

        await transaction.ExecuteAsync(UpdateSql, new
        {
            adminId,
            passwordHash = hasher.Hash(newPassword),
            changedAt = timeProvider.GetUtcNow()
        });
        await transaction.CommitAsync();
    }
}

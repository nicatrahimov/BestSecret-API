using BestSecret.Admins.Commands;
using BestSecret.Admins.Exceptions;
using BestSecret.Admins.Implementation.Passwords;
using BestSecret.Admins.Implementation.Validators;
using BestSecret.Sql.Transactions;

namespace BestSecret.Admins.Implementation.Commands;

internal sealed class SetAdminPasswordCommand(
    IBestSecretTransactionFactory transactionFactory,
    IAdminUserValidator validator,
    IAdminPasswordHasher hasher,
    TimeProvider timeProvider) : ISetAdminPasswordCommand
{
    private const string UpdateSql = """
        UPDATE admin_users
        SET password_hash = @passwordHash, password_changed_at = GREATEST(@changedAt, password_changed_at + interval '1 microsecond')
        WHERE id = @adminId
        """;

    public async Task ExecuteAsync(Guid adminId, string newPassword)
    {
        var errors = validator.ValidatePassword(newPassword, "password");
        if (errors.Count > 0)
        {
            throw new AdminValidationException(errors);
        }

        await using var transaction = await transactionFactory.BeginAsync();

        var updated = await transaction.ExecuteAsync(UpdateSql, new
        {
            adminId,
            passwordHash = hasher.Hash(newPassword),
            changedAt = timeProvider.GetUtcNow()
        });
        if (updated == 0)
        {
            throw new AdminNotFoundException(adminId);
        }

        await transaction.CommitAsync();
    }
}

using BestSecret.Admins.Commands;
using BestSecret.Admins.Exceptions;
using BestSecret.Admins.Implementation.Passwords;
using BestSecret.Admins.Implementation.Validators;
using BestSecret.Admins.Models;
using BestSecret.Sql.Transactions;

namespace BestSecret.Admins.Implementation.Commands;

internal sealed class EnsureFirstAdminCommand(
    IBestSecretTransactionFactory transactionFactory,
    IAdminUserValidator validator,
    IAdminPasswordHasher hasher) : IEnsureFirstAdminCommand
{
    private const string AnyAdminSql = """
        SELECT EXISTS (SELECT 1 FROM admin_users)
        """;

    private const string InsertSql = """
        INSERT INTO admin_users (id, username, password_hash)
        VALUES (@id, @username, @passwordHash)
        """;

    public async Task<FirstAdminResult> ExecuteAsync(string? username, string? password)
    {
        await using var transaction = await transactionFactory.BeginAsync();

        if (await transaction.QuerySingleOrDefaultAsync<bool>(AnyAdminSql))
        {
            return FirstAdminResult.AlreadyExists;
        }

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return FirstAdminResult.MissingCredentials;
        }

        var trimmed = username.Trim();
        var errors = validator.ValidateUsername(trimmed)
            .Concat(validator.ValidatePassword(password, "password"))
            .ToDictionary(e => e.Key, e => e.Value);
        if (errors.Count > 0)
        {
            throw new AdminValidationException(errors);
        }

        await transaction.ExecuteAsync(InsertSql, new
        {
            id = Guid.CreateVersion7(),
            username = trimmed,
            passwordHash = hasher.Hash(password)
        });
        await transaction.CommitAsync();

        return FirstAdminResult.Created;
    }
}

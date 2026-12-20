using BestSecret.Admins.Commands;
using BestSecret.Admins.Exceptions;
using BestSecret.Admins.Implementation.Passwords;
using BestSecret.Admins.Implementation.Validators;
using BestSecret.Admins.Models;
using BestSecret.Sql.Transactions;

namespace BestSecret.Admins.Implementation.Commands;

internal sealed class CreateAdminUserCommand(
    IBestSecretTransactionFactory transactionFactory,
    IAdminUserValidator validator,
    IAdminPasswordHasher hasher) : ICreateAdminUserCommand
{
    private const string TakenSql = """
        SELECT EXISTS (SELECT 1 FROM admin_users WHERE lower(username) = lower(@username))
        """;

    private const string InsertSql = """
        INSERT INTO admin_users (id, username, password_hash)
        VALUES (@id, @username, @passwordHash)
        """;

    public async Task<Guid> ExecuteAsync(CreateAdminUserModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var username = model.Username?.Trim();
        var errors = validator.ValidateUsername(username)
            .Concat(validator.ValidatePassword(model.Password, "password"))
            .ToDictionary(e => e.Key, e => e.Value);
        if (errors.Count > 0)
        {
            throw new AdminValidationException(errors);
        }

        await using var transaction = await transactionFactory.BeginAsync();

        if (await transaction.QuerySingleOrDefaultAsync<bool>(TakenSql, new { username }))
        {
            throw new AdminValidationException(new Dictionary<string, string[]>
            {
                ["username"] = ["This username is already taken."]
            });
        }

        var id = Guid.CreateVersion7();
        await transaction.ExecuteAsync(InsertSql, new { id, username, passwordHash = hasher.Hash(model.Password) });
        await transaction.CommitAsync();

        return id;
    }
}

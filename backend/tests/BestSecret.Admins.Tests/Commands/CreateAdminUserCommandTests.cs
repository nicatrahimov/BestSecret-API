using System.Text.Json;
using BestSecret.Admins.Exceptions;
using BestSecret.Admins.Implementation.Commands;
using BestSecret.Admins.Implementation.Passwords;
using BestSecret.Admins.Implementation.Validators;
using BestSecret.Admins.Models;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Admins.Tests.Commands;

public sealed class CreateAdminUserCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IAdminPasswordHasher _hasher = Substitute.For<IAdminPasswordHasher>();
    private readonly CreateAdminUserCommand _command;

    public CreateAdminUserCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _hasher.Hash(Arg.Any<string>()).Returns("hashed");
        _command = new CreateAdminUserCommand(_transactionFactory, new AdminUserValidator(), _hasher);
    }

    private void UsernameTaken(bool taken) =>
        _transaction.QuerySingleOrDefaultAsync<bool>(Arg.Any<string>(), Arg.Any<object?>()).Returns(taken);

    private bool Inserted() =>
        _transaction.ReceivedCalls().Any(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));

    [Fact]
    public async Task Inserts_trimmed_username_and_hash_and_returns_the_id()
    {
        UsernameTaken(false);

        var id = await _command.ExecuteAsync(new CreateAdminUserModel(" second ", "a-long-password"));

        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));
        var parameters = JsonSerializer.SerializeToElement(call.GetArguments()[1]);
        Assert.Equal(id, parameters.GetProperty("id").GetGuid());
        Assert.Equal("second", parameters.GetProperty("username").GetString());
        Assert.Equal("hashed", parameters.GetProperty("passwordHash").GetString());
        Assert.DoesNotContain("a-long-password", parameters.GetRawText());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Duplicate_username_throws_username_error_and_does_not_insert()
    {
        UsernameTaken(true);

        var exception = await Assert.ThrowsAsync<AdminValidationException>(
            () => _command.ExecuteAsync(new CreateAdminUserModel("Admin", "a-long-password")));

        Assert.Equal("This username is already taken.", Assert.Single(exception.Errors["username"]));
        Assert.False(Inserted());
    }

    [Fact]
    public async Task Invalid_fields_report_both_keys_without_touching_the_database()
    {
        var exception = await Assert.ThrowsAsync<AdminValidationException>(
            () => _command.ExecuteAsync(new CreateAdminUserModel("a b", "short")));

        Assert.Contains("username", exception.Errors.Keys);
        Assert.Contains("password", exception.Errors.Keys);
        await _transactionFactory.DidNotReceive().BeginAsync();
    }
}

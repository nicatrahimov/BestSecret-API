using System.Text.Json;
using BestSecret.Admins.Exceptions;
using BestSecret.Admins.Implementation.Commands;
using BestSecret.Admins.Implementation.Passwords;
using BestSecret.Admins.Implementation.Validators;
using BestSecret.Admins.Models;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Admins.Tests.Commands;

public sealed class EnsureFirstAdminCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IAdminPasswordHasher _hasher = Substitute.For<IAdminPasswordHasher>();
    private readonly EnsureFirstAdminCommand _command;

    public EnsureFirstAdminCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _hasher.Hash(Arg.Any<string>()).Returns("hashed");
        _command = new EnsureFirstAdminCommand(_transactionFactory, new AdminUserValidator(), _hasher);
    }

    private void ExistingAdmins(bool exist) =>
        _transaction.QuerySingleOrDefaultAsync<bool>(Arg.Any<string>(), Arg.Any<object?>()).Returns(exist);

    private bool Inserted() =>
        _transaction.ReceivedCalls().Any(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));

    [Fact]
    public async Task Existing_admin_gives_AlreadyExists_and_no_insert()
    {
        ExistingAdmins(true);

        var result = await _command.ExecuteAsync("admin", "a-long-password");

        Assert.Equal(FirstAdminResult.AlreadyExists, result);
        Assert.False(Inserted());
    }

    [Theory]
    [InlineData(null, "a-long-password")]
    [InlineData("", "a-long-password")]
    [InlineData("  ", "a-long-password")]
    [InlineData("admin", null)]
    [InlineData("admin", "")]
    [InlineData("admin", "   ")]
    public async Task Blank_credentials_give_MissingCredentials(string? username, string? password)
    {
        ExistingAdmins(false);

        var result = await _command.ExecuteAsync(username, password);

        Assert.Equal(FirstAdminResult.MissingCredentials, result);
        Assert.False(Inserted());
    }

    [Fact]
    public async Task Inserts_trimmed_username_and_hash_never_the_plain_password()
    {
        ExistingAdmins(false);

        var result = await _command.ExecuteAsync("  admin ", "a-long-password");

        Assert.Equal(FirstAdminResult.Created, result);
        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));
        var parameters = JsonSerializer.SerializeToElement(call.GetArguments()[1]);
        Assert.NotEqual(Guid.Empty, parameters.GetProperty("id").GetGuid());
        Assert.Equal("admin", parameters.GetProperty("username").GetString());
        Assert.Equal("hashed", parameters.GetProperty("passwordHash").GetString());
        Assert.DoesNotContain("a-long-password", parameters.GetRawText());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Invalid_password_throws_validation_exception_and_does_not_insert()
    {
        ExistingAdmins(false);

        var exception = await Assert.ThrowsAsync<AdminValidationException>(() => _command.ExecuteAsync("admin", "short"));

        Assert.Contains("password", exception.Errors.Keys);
        Assert.False(Inserted());
    }

    [Fact]
    public async Task Invalid_username_throws_validation_exception()
    {
        ExistingAdmins(false);

        var exception = await Assert.ThrowsAsync<AdminValidationException>(() => _command.ExecuteAsync("a b", "a-long-password"));

        Assert.Contains("username", exception.Errors.Keys);
    }
}

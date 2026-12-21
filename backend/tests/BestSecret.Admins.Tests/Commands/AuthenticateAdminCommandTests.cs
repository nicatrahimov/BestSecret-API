using System.Text.Json;
using BestSecret.Admins.Implementation.Commands;
using BestSecret.Admins.Implementation.Commands.Rows;
using BestSecret.Admins.Implementation.Passwords;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Admins.Tests.Commands;

public sealed class AuthenticateAdminCommandTests
{
    private static readonly Guid AdminId = Guid.CreateVersion7();
    private static readonly DateTime Created = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IAdminPasswordHasher _hasher = Substitute.For<IAdminPasswordHasher>();
    private readonly AuthenticateAdminCommand _command;

    public AuthenticateAdminCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(1);
        _command = new AuthenticateAdminCommand(_transactionFactory, _hasher);
    }

    private void Existing(string username = "admin") =>
        _transaction.QuerySingleOrDefaultAsync<AdminCredentialRow>(Arg.Any<string>(), Arg.Any<object?>())
            .Returns(new AdminCredentialRow(AdminId, username, "stored-hash", Created, null, Created));

    private bool Updated() =>
        _transaction.ReceivedCalls().Any(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));

    [Fact]
    public async Task Unknown_user_returns_null_and_still_verifies_once_against_a_dummy_hash()
    {
        var result = await _command.ExecuteAsync("nobody", "whatever-password");

        Assert.Null(result);
        _hasher.Received(1).Verify(Arg.Any<string>(), "whatever-password");
        Assert.False(Updated());
    }

    [Fact]
    public async Task Wrong_password_returns_null_and_does_not_update_last_login()
    {
        Existing();
        _hasher.Verify("stored-hash", "wrong-password").Returns(false);

        var result = await _command.ExecuteAsync("admin", "wrong-password");

        Assert.Null(result);
        Assert.False(Updated());
    }

    [Fact]
    public async Task Success_returns_the_model_and_updates_last_login()
    {
        Existing();
        _hasher.Verify("stored-hash", "right-password").Returns(true);

        var result = await _command.ExecuteAsync("admin", "right-password");

        Assert.NotNull(result);
        Assert.Equal(AdminId, result.Id);
        Assert.Equal("admin", result.Username);
        Assert.Equal(Created, result.CreatedAt);
        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));
        Assert.Equal(AdminId, JsonSerializer.SerializeToElement(call.GetArguments()[1]).GetProperty("id").GetGuid());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Username_match_is_case_insensitive()
    {
        Existing("admin");
        _hasher.Verify("stored-hash", "right-password").Returns(true);

        var result = await _command.ExecuteAsync("ADMIN", "right-password");

        Assert.NotNull(result);
        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QuerySingleOrDefaultAsync));
        Assert.Contains("lower(username) = lower(@username)", (string)call.GetArguments()[0]!);
        Assert.Equal("ADMIN", JsonSerializer.SerializeToElement(call.GetArguments()[1]).GetProperty("username").GetString());
    }

    [Fact]
    public async Task Concurrent_reset_rejects_verified_snapshot()
    {
        Existing();
        _hasher.Verify("stored-hash", "right-password").Returns(true);
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(0);
        Assert.Null(await _command.ExecuteAsync("admin", "right-password"));
        await _transaction.DidNotReceive().CommitAsync();
    }
}

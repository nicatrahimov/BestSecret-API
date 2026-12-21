using System.Text.Json;
using BestSecret.Admins.Exceptions;
using BestSecret.Admins.Implementation.Commands;
using BestSecret.Admins.Implementation.Passwords;
using BestSecret.Admins.Implementation.Validators;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Admins.Tests.Commands;

public sealed class ChangeOwnPasswordCommandTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 30, 0, TimeSpan.Zero);

    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IAdminPasswordHasher _hasher = Substitute.For<IAdminPasswordHasher>();
    private readonly TimeProvider _timeProvider = Substitute.For<TimeProvider>();
    private readonly ChangeOwnPasswordCommand _command;

    public ChangeOwnPasswordCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _hasher.Hash(Arg.Any<string>()).Returns("new-hash");
        _hasher.Verify("old-hash", "old-password-123").Returns(true);
        _timeProvider.GetUtcNow().Returns(Now);
        _transaction.QuerySingleOrDefaultAsync<string>(Arg.Any<string>(), Arg.Any<object?>()).Returns("old-hash");
        _transaction.QuerySingleOrDefaultAsync<DateTime?>(Arg.Any<string>(), Arg.Any<object?>()).Returns(Now.UtcDateTime);
        _command = new ChangeOwnPasswordCommand(_transactionFactory, new AdminUserValidator(), _hasher, _timeProvider);
    }

    private bool Updated() =>
        _transaction.ReceivedCalls().Any(c => c.GetMethodInfo().IsGenericMethod && c.GetMethodInfo().GetGenericArguments()[0] == typeof(DateTime?));

    [Fact]
    public async Task Writes_the_new_hash_and_the_app_clock_time_never_the_plain_password()
    {
        var id = Guid.CreateVersion7();

        await _command.ExecuteAsync(id, "old-password-123", "a-brand-new-password");

        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().IsGenericMethod && c.GetMethodInfo().GetGenericArguments()[0] == typeof(DateTime?));
        Assert.Contains("password_changed_at", (string)call.GetArguments()[0]!);
        var parameters = JsonSerializer.SerializeToElement(call.GetArguments()[1]);
        Assert.Equal(id, parameters.GetProperty("adminId").GetGuid());
        Assert.Equal("new-hash", parameters.GetProperty("passwordHash").GetString());
        Assert.Equal(Now, parameters.GetProperty("changedAt").GetDateTimeOffset());
        Assert.DoesNotContain("a-brand-new-password", parameters.GetRawText());
        Assert.DoesNotContain("old-password-123", parameters.GetRawText());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Wrong_current_password_throws_currentPassword_error_and_does_not_update()
    {
        var exception = await Assert.ThrowsAsync<AdminValidationException>(
            () => _command.ExecuteAsync(Guid.CreateVersion7(), "wrong-password-1", "a-brand-new-password"));

        Assert.Equal("Current password is incorrect.", Assert.Single(exception.Errors["currentPassword"]));
        Assert.False(Updated());
        await _transaction.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Invalid_new_password_throws_newPassword_error_without_touching_the_database()
    {
        var exception = await Assert.ThrowsAsync<AdminValidationException>(
            () => _command.ExecuteAsync(Guid.CreateVersion7(), "old-password-123", "short"));

        Assert.Contains("newPassword", exception.Errors.Keys);
        await _transactionFactory.DidNotReceive().BeginAsync();
    }

    [Fact]
    public async Task Unknown_admin_throws_not_found()
    {
        _transaction.QuerySingleOrDefaultAsync<string>(Arg.Any<string>(), Arg.Any<object?>()).Returns((string?)null);

        await Assert.ThrowsAsync<AdminNotFoundException>(
            () => _command.ExecuteAsync(Guid.CreateVersion7(), "old-password-123", "a-brand-new-password"));

        Assert.False(Updated());
    }

    [Fact]
    public async Task Concurrent_reset_blocks_password_change()
    {
        _transaction.QuerySingleOrDefaultAsync<DateTime?>(Arg.Any<string>(), Arg.Any<object?>()).Returns((DateTime?)null);
        await Assert.ThrowsAsync<AdminValidationException>(() => _command.ExecuteAsync(Guid.CreateVersion7(), "old-password-123", "a-brand-new-password"));
        await _transaction.DidNotReceive().CommitAsync();
    }
}

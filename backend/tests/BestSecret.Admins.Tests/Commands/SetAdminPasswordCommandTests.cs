using System.Text.Json;
using BestSecret.Admins.Exceptions;
using BestSecret.Admins.Implementation.Commands;
using BestSecret.Admins.Implementation.Passwords;
using BestSecret.Admins.Implementation.Validators;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Admins.Tests.Commands;

public sealed class SetAdminPasswordCommandTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 30, 0, TimeSpan.Zero);

    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IAdminPasswordHasher _hasher = Substitute.For<IAdminPasswordHasher>();
    private readonly TimeProvider _timeProvider = Substitute.For<TimeProvider>();
    private readonly SetAdminPasswordCommand _command;

    public SetAdminPasswordCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _hasher.Hash(Arg.Any<string>()).Returns("hashed");
        _timeProvider.GetUtcNow().Returns(Now);
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(1);
        _command = new SetAdminPasswordCommand(_transactionFactory, new AdminUserValidator(), _hasher, _timeProvider);
    }

    [Fact]
    public async Task Writes_the_hash_and_the_app_clock_time_never_the_plain_password()
    {
        var id = Guid.CreateVersion7();

        await _command.ExecuteAsync(id, "a-brand-new-password");

        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));
        Assert.Contains("password_changed_at", (string)call.GetArguments()[0]!);
        var parameters = JsonSerializer.SerializeToElement(call.GetArguments()[1]);
        Assert.Equal(id, parameters.GetProperty("adminId").GetGuid());
        Assert.Equal("hashed", parameters.GetProperty("passwordHash").GetString());
        Assert.Equal(Now, parameters.GetProperty("changedAt").GetDateTimeOffset());
        Assert.DoesNotContain("a-brand-new-password", parameters.GetRawText());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Invalid_password_throws_password_error_and_does_not_update()
    {
        var exception = await Assert.ThrowsAsync<AdminValidationException>(() => _command.ExecuteAsync(Guid.CreateVersion7(), "short"));

        Assert.Contains("password", exception.Errors.Keys);
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Unknown_admin_throws_not_found_and_does_not_commit()
    {
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(0);

        await Assert.ThrowsAsync<AdminNotFoundException>(() => _command.ExecuteAsync(Guid.CreateVersion7(), "a-brand-new-password"));

        await _transaction.DidNotReceive().CommitAsync();
    }
}

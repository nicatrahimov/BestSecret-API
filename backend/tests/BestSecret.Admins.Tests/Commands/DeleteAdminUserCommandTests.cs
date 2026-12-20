using BestSecret.Admins.Exceptions;
using BestSecret.Admins.Implementation.Commands;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Admins.Tests.Commands;

public sealed class DeleteAdminUserCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly DeleteAdminUserCommand _command;

    public DeleteAdminUserCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _command = new DeleteAdminUserCommand(_transactionFactory);
    }

    private void Setup(bool exists, int count)
    {
        _transaction.QuerySingleOrDefaultAsync<bool>(Arg.Any<string>(), Arg.Any<object?>()).Returns(exists);
        _transaction.QuerySingleOrDefaultAsync<int>(Arg.Any<string>(), Arg.Any<object?>()).Returns(count);
    }

    private IEnumerable<string> ExecutedSql() =>
        _transaction.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync))
            .Select(c => (string)c.GetArguments()[0]!);

    private bool Deleted() =>
        ExecutedSql().Any(s => s.StartsWith("DELETE"));

    [Fact]
    public async Task Unknown_id_throws_not_found()
    {
        Setup(exists: false, count: 3);

        await Assert.ThrowsAsync<AdminNotFoundException>(() => _command.ExecuteAsync(Guid.CreateVersion7(), Guid.CreateVersion7()));

        Assert.False(Deleted());
    }

    [Fact]
    public async Task Unknown_id_that_is_also_the_caller_still_throws_not_found()
    {
        Setup(exists: false, count: 1);
        var id = Guid.CreateVersion7();

        await Assert.ThrowsAsync<AdminNotFoundException>(() => _command.ExecuteAsync(id, id));
    }

    [Fact]
    public async Task Deleting_oneself_throws_conflict()
    {
        Setup(exists: true, count: 3);
        var id = Guid.CreateVersion7();

        var exception = await Assert.ThrowsAsync<AdminConflictException>(() => _command.ExecuteAsync(id, id));

        Assert.Equal("You cannot delete your own account.", exception.Message);
        Assert.False(Deleted());
    }

    [Fact]
    public async Task Deleting_the_last_admin_throws_conflict()
    {
        Setup(exists: true, count: 1);

        var exception = await Assert.ThrowsAsync<AdminConflictException>(
            () => _command.ExecuteAsync(Guid.CreateVersion7(), Guid.CreateVersion7()));

        Assert.Equal("The last admin cannot be deleted.", exception.Message);
        Assert.False(Deleted());
    }

    [Fact]
    public async Task Deletes_another_admin_and_commits()
    {
        Setup(exists: true, count: 2);
        var id = Guid.CreateVersion7();

        await _command.ExecuteAsync(id, Guid.CreateVersion7());

        Assert.True(Deleted());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Takes_the_table_lock_before_any_check_and_before_the_delete()
    {
        Setup(exists: true, count: 2);
        var order = new List<string>();
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(call =>
        {
            order.Add(((string)call[0]).StartsWith("LOCK") ? "lock" : "delete");
            return 1;
        });
        _transaction.QuerySingleOrDefaultAsync<bool>(Arg.Any<string>(), Arg.Any<object?>()).Returns(_ =>
        {
            order.Add("exists");
            return true;
        });
        _transaction.QuerySingleOrDefaultAsync<int>(Arg.Any<string>(), Arg.Any<object?>()).Returns(_ =>
        {
            order.Add("count");
            return 2;
        });

        await _command.ExecuteAsync(Guid.CreateVersion7(), Guid.CreateVersion7());

        Assert.Equal(["lock", "exists", "count", "delete"], order);
        Assert.Contains("SHARE ROW EXCLUSIVE", ExecutedSql().First());
    }

    [Fact]
    public async Task Checks_that_fail_still_ran_under_the_lock()
    {
        Setup(exists: true, count: 1);

        await Assert.ThrowsAsync<AdminConflictException>(() => _command.ExecuteAsync(Guid.CreateVersion7(), Guid.CreateVersion7()));

        Assert.StartsWith("LOCK TABLE admin_users", Assert.Single(ExecutedSql()));
    }
}

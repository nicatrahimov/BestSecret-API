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

    private bool Deleted() =>
        _transaction.ReceivedCalls().Any(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));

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
}

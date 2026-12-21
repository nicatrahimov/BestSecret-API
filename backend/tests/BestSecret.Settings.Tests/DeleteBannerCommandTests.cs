using BestSecret.Logging;
using BestSecret.Settings.Exceptions;
using BestSecret.Settings.Implementation.Commands;
using BestSecret.Settings.Implementation.Commands.Rows;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;
using NSubstitute;

namespace BestSecret.Settings.Tests;

public sealed class DeleteBannerCommandTests
{
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IImageStore _store = Substitute.For<IImageStore>();
    private readonly IBestSecretLogger _logger = Substitute.For<IBestSecretLogger>();
    private readonly DeleteBannerCommand _command;
    private readonly Guid _id = Guid.CreateVersion7();

    public DeleteBannerCommandTests()
    {
        var factory = Substitute.For<IBestSecretTransactionFactory>();
        factory.BeginAsync().Returns(_transaction);
        _command = new DeleteBannerCommand(factory, _store, _logger);
    }

    [Fact]
    public async Task Confirmed_deletion_still_cleans_folder_when_transaction_disposal_fails()
    {
        var error = new IOException("Disposal failed.");
        _transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(Arg.Any<string>(), Arg.Any<object>()).Returns(new ImageKeyRow("current"));
        _transaction.When(transaction => transaction.DisposeAsync().AsTask()).Do(_ => throw error);

        await _command.ExecuteAsync(_id);

        await _transaction.Received().CommitAsync();
        await _store.Received().DeleteFolderAsync($"banners/{_id}");
        _logger.Received().LogWarning(error, Arg.Any<string>(), _id);
    }
    [Fact]
    public async Task Missing_banner_does_not_delete_files()
    {
        await Assert.ThrowsAsync<BannerNotFoundException>(() => _command.ExecuteAsync(_id));
        await _store.DidNotReceive().DeleteFolderAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Unknown_commit_outcome_preserves_images()
    {
        _transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(Arg.Any<string>(), Arg.Any<object>()).Returns(new ImageKeyRow("current"));
        _transaction.CommitAsync().Returns(Task.FromException(new IOException()));
        await Assert.ThrowsAsync<IOException>(() => _command.ExecuteAsync(_id));
        await _store.DidNotReceive().DeleteFolderAsync(Arg.Any<string>());
        _logger.Received().LogError(Arg.Any<IOException>(), Arg.Any<string>(), $"banners/{_id}", "current");
    }

    [Fact]
    public async Task Folder_cleanup_failure_logs_committed_key()
    {
        _transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(Arg.Any<string>(), Arg.Any<object>()).Returns(new ImageKeyRow("current"));
        _store.DeleteFolderAsync(Arg.Any<string>()).Returns(Task.FromException(new IOException()));
        await _command.ExecuteAsync(_id);
        await _transaction.Received().CommitAsync();
        _logger.Received().LogWarning(Arg.Any<IOException>(), Arg.Any<string>(), $"banners/{_id}", "current");
    }
}

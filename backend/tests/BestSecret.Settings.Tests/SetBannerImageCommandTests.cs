using System.Text.Json;
using BestSecret.Settings.Exceptions;
using BestSecret.Settings.Implementation.Commands;
using BestSecret.Settings.Implementation.Commands.Rows;
using BestSecret.Logging;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;
using NSubstitute;

namespace BestSecret.Settings.Tests;

public sealed class SetBannerImageCommandTests
{
    private readonly Guid _id = Guid.CreateVersion7();
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IImageStore _imageStore = Substitute.For<IImageStore>();
    private readonly IBestSecretLogger _logger = Substitute.For<IBestSecretLogger>();
    private readonly MemoryStream _file = new([1, 2, 3]);
    private readonly SetBannerImageCommand _command;

    public SetBannerImageCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(new ImageKeyRow("banners/old/img"));
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(1);
        _imageStore.SaveAsync(_file, $"banners/{_id}").Returns(new StoredImageModel("banners/new/img", 100, 100));
        _command = new SetBannerImageCommand(_transactionFactory, _imageStore, _logger);
    }

    [Fact]
    public async Task Unknown_id_throws_not_found_before_saving_anything()
    {
        _transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns((ImageKeyRow?)null);

        var exception = await Assert.ThrowsAsync<BannerNotFoundException>(() => _command.ExecuteAsync(_id, _file));

        Assert.Equal(_id, exception.BannerId);
        await _imageStore.DidNotReceive().SaveAsync(Arg.Any<Stream>(), Arg.Any<string>());
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Saves_the_file_updates_the_key_and_returns_it()
    {
        var key = await _command.ExecuteAsync(_id, _file);

        Assert.Equal("banners/new/img", key);
        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));
        var parameters = JsonSerializer.SerializeToElement(call.GetArguments()[1]);
        Assert.Equal(_id, parameters.GetProperty("id").GetGuid());
        Assert.Equal("banners/new/img", parameters.GetProperty("imageKey").GetString());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Replacing_deletes_the_old_key_after_the_commit()
    {
        await _command.ExecuteAsync(_id, _file);

        Received.InOrder(() =>
        {
            _transaction.CommitAsync();
            _ = _transaction.DisposeAsync().AsTask();
            _imageStore.DeleteAsync("banners/old/img");
        });
        await _imageStore.DidNotReceive().DeleteAsync("banners/new/img");
    }

    [Fact]
    public async Task First_image_has_no_old_key_to_delete()
    {
        _transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(new ImageKeyRow(null));

        await _command.ExecuteAsync(_id, _file);

        await _imageStore.DidNotReceive().DeleteAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task A_failed_update_deletes_the_new_key_and_keeps_the_old_one()
    {
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns<int>(_ => throw new InvalidOperationException("boom"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _command.ExecuteAsync(_id, _file));

        await _imageStore.Received(1).DeleteAsync("banners/new/img");
        await _imageStore.DidNotReceive().DeleteAsync("banners/old/img");
    }

    [Fact]
    public async Task An_update_without_a_matching_row_deletes_the_new_key_and_throws_not_found()
    {
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(0);

        await Assert.ThrowsAsync<BannerNotFoundException>(() => _command.ExecuteAsync(_id, _file));

        await _imageStore.Received(1).DeleteAsync("banners/new/img");
        await _transaction.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task An_invalid_image_throws_and_leaves_the_banner_untouched()
    {
        _imageStore.SaveAsync(_file, Arg.Any<string>()).Returns<StoredImageModel>(_ => throw new InvalidImageException("bad"));

        await Assert.ThrowsAsync<InvalidImageException>(() => _command.ExecuteAsync(_id, _file));

        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
        await _imageStore.DidNotReceive().DeleteAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task A_commit_that_takes_effect_then_throws_keeps_both_images_and_rethrows()
    {
        var publicKey = "banners/old/img";
        string? pendingKey = null;
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(call =>
        {
            pendingKey = JsonSerializer.SerializeToElement(call[1]).GetProperty("imageKey").GetString();
            return Task.FromResult(1);
        });
        var commitError = new IOException("Commit acknowledgement was lost.");
        _transaction.CommitAsync().Returns(_ =>
        {
            publicKey = pendingKey;
            return Task.FromException(commitError);
        });

        var error = await Assert.ThrowsAsync<IOException>(() => _command.ExecuteAsync(_id, _file));

        Assert.Same(commitError, error);
        Assert.Equal("banners/new/img", publicKey);
        _logger.Received(1).LogError(commitError,
            Arg.Is<string>(message => message.Contains("{PreviousImageKey}") && message.Contains("{NewImageKey}")),
            _id, "banners/old/img", "banners/new/img");
        await _imageStore.DidNotReceive().DeleteAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task An_old_file_delete_failure_still_returns_the_committed_key()
    {
        var cleanupError = new IOException("Storage unavailable.");
        _imageStore.DeleteAsync("banners/old/img").Returns(Task.FromException(cleanupError));

        var key = await _command.ExecuteAsync(_id, _file);

        Assert.Equal("banners/new/img", key);
        await _transaction.Received(1).CommitAsync();
        await _imageStore.DidNotReceive().DeleteAsync(key);
        _logger.Received(1).LogWarning(cleanupError, Arg.Is<string>(message => message.Contains("{ImageKey}")), _id, "banners/old/img");
    }

    [Fact]
    public async Task A_cleanup_failure_preserves_the_original_update_error()
    {
        var updateError = new InvalidOperationException("Update failed.");
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(Task.FromException<int>(updateError));
        var cleanupError = new IOException("Storage unavailable.");
        _imageStore.DeleteAsync("banners/new/img").Returns(Task.FromException(cleanupError));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => _command.ExecuteAsync(_id, _file));

        Assert.Same(updateError, error);
        _logger.Received(1).LogWarning(cleanupError, Arg.Is<string>(message => message.Contains("{ImageKey}")), _id, "banners/new/img");
        await _transaction.DidNotReceive().CommitAsync();
    }
}

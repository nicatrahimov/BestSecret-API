using BestSecret.Logging;
using System.Text.Json;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Implementation.Commands;
using BestSecret.Categories.Implementation.Commands.Rows;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;
using NSubstitute;

namespace BestSecret.Categories.Tests.Commands;

public sealed class SetCategoryImageCommandTests
{
    private readonly Guid _id = Guid.CreateVersion7();
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IImageStore _imageStore = Substitute.For<IImageStore>();
    private readonly MemoryStream _file = new([1, 2, 3]);
    private readonly SetCategoryImageCommand _command;

    public SetCategoryImageCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(new ImageKeyRow("categories/old/img"));
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(1);
        _imageStore.SaveAsync(_file, $"categories/{_id}").Returns(new StoredImageModel("categories/new/img", 100, 100));
        _command = new SetCategoryImageCommand(_transactionFactory, _imageStore, Substitute.For<IBestSecretLogger>());
    }

    [Fact]
    public async Task Unknown_id_throws_not_found_before_saving_anything()
    {
        _transaction.QuerySingleOrDefaultAsync<ImageKeyRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns((ImageKeyRow?)null);

        var exception = await Assert.ThrowsAsync<CategoryNotFoundException>(() => _command.ExecuteAsync(_id, _file));

        Assert.Equal(_id, exception.CategoryId);
        await _imageStore.DidNotReceive().SaveAsync(Arg.Any<Stream>(), Arg.Any<string>());
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Saves_the_file_updates_the_key_and_returns_it()
    {
        var key = await _command.ExecuteAsync(_id, _file);

        Assert.Equal("categories/new/img", key);
        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));
        var parameters = JsonSerializer.SerializeToElement(call.GetArguments()[1]);
        Assert.Equal(_id, parameters.GetProperty("id").GetGuid());
        Assert.Equal("categories/new/img", parameters.GetProperty("imageKey").GetString());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Replacing_deletes_the_old_key_after_the_commit()
    {
        await _command.ExecuteAsync(_id, _file);

        Received.InOrder(() =>
        {
            _transaction.CommitAsync();
            _imageStore.DeleteAsync("categories/old/img");
        });
        await _imageStore.DidNotReceive().DeleteAsync("categories/new/img");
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

        await _imageStore.Received(1).DeleteAsync("categories/new/img");
        await _imageStore.DidNotReceive().DeleteAsync("categories/old/img");
    }

    [Fact]
    public async Task A_category_deleted_meanwhile_deletes_the_new_key_and_throws_not_found()
    {
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(0);

        await Assert.ThrowsAsync<CategoryNotFoundException>(() => _command.ExecuteAsync(_id, _file));

        await _imageStore.Received(1).DeleteAsync("categories/new/img");
        await _transaction.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task An_invalid_image_throws_and_leaves_the_category_untouched()
    {
        _imageStore.SaveAsync(_file, Arg.Any<string>()).Returns<StoredImageModel>(_ => throw new InvalidImageException("bad"));

        await Assert.ThrowsAsync<InvalidImageException>(() => _command.ExecuteAsync(_id, _file));

        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
        await _imageStore.DidNotReceive().DeleteAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Ambiguous_commit_keeps_files()
    {
        _transaction.CommitAsync().Returns(Task.FromException(new IOException()));
        await Assert.ThrowsAsync<IOException>(() => _command.ExecuteAsync(_id, _file));
        await _imageStore.DidNotReceive().DeleteAsync(Arg.Any<string>());
    }
}

using BestSecret.Logging;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Implementation.Commands;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;
using NSubstitute;

namespace BestSecret.Products.Tests.Commands;

public sealed class DeleteProductCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IImageStore _imageStore = Substitute.For<IImageStore>();
    private readonly Guid _id = Guid.CreateVersion7();
    private readonly DeleteProductCommand _command;

    public DeleteProductCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _command = new DeleteProductCommand(_transactionFactory, _imageStore, Substitute.For<IBestSecretLogger>());
    }

    [Fact]
    public async Task Commits_the_delete_before_removing_the_image_folder()
    {
        _transaction.ExecuteAsync(Arg.Is<string>(s => s.StartsWith("DELETE FROM products")), Arg.Any<object?>()).Returns(1);

        await _command.ExecuteAsync(_id);

        Received.InOrder(() =>
        {
            _transaction.ExecuteAsync(Arg.Is<string>(s => s.StartsWith("DELETE FROM products")), Arg.Any<object?>());
            _transaction.CommitAsync();
            _imageStore.DeleteFolderAsync($"products/{_id}");
        });
    }

    [Fact]
    public async Task Unknown_id_throws_not_found_and_touches_no_files()
    {
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(0);

        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(() => _command.ExecuteAsync(_id));

        Assert.Equal(_id, exception.ProductId);
        await _transaction.DidNotReceive().CommitAsync();
        await _imageStore.DidNotReceive().DeleteFolderAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Confirmed_delete_survives_disposal_and_cleanup_failures()
    {
        _transaction.ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(1);
        _transaction.When(t => t.DisposeAsync().AsTask()).Do(_ => throw new IOException());
        _imageStore.DeleteFolderAsync(Arg.Any<string>()).Returns(Task.FromException(new IOException()));

        await _command.ExecuteAsync(_id);

        await _transaction.Received().CommitAsync();
        await _imageStore.Received().DeleteFolderAsync(Arg.Any<string>());
    }
}

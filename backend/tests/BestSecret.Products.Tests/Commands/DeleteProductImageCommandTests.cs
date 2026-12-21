using BestSecret.Logging;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Implementation.Commands;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;
using NSubstitute;

namespace BestSecret.Products.Tests.Commands;

public sealed class DeleteProductImageCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IImageStore _imageStore = Substitute.For<IImageStore>();
    private readonly Guid _productId = Guid.CreateVersion7();
    private readonly Guid _imageId = Guid.CreateVersion7();
    private readonly DeleteProductImageCommand _command;

    public DeleteProductImageCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _command = new DeleteProductImageCommand(_transactionFactory, _imageStore, Substitute.For<IBestSecretLogger>());
    }

    [Fact]
    public async Task Deletes_the_files_only_after_the_commit()
    {
        _transaction.QuerySingleOrDefaultAsync<string>(Arg.Is<string>(s => s.StartsWith("DELETE FROM product_images")), Arg.Any<object?>())
            .Returns("products/p/a");

        await _command.ExecuteAsync(_productId, _imageId);

        Received.InOrder(() =>
        {
            _transaction.QuerySingleOrDefaultAsync<string>(Arg.Is<string>(s => s.StartsWith("DELETE FROM product_images")), Arg.Any<object?>());
            _transaction.CommitAsync();
            _imageStore.DeleteAsync("products/p/a");
        });
    }

    [Fact]
    public async Task Unknown_image_throws_not_found_and_touches_no_files()
    {
        _transaction.QuerySingleOrDefaultAsync<string>(Arg.Any<string>(), Arg.Any<object?>()).Returns((string?)null);

        var exception = await Assert.ThrowsAsync<ProductImageNotFoundException>(() => _command.ExecuteAsync(_productId, _imageId));

        Assert.Equal((_productId, _imageId), (exception.ProductId, exception.ImageId));
        await _transaction.DidNotReceive().CommitAsync();
        await _imageStore.DidNotReceive().DeleteAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Confirmed_delete_survives_disposal_and_cleanup_failures()
    {
        _transaction.QuerySingleOrDefaultAsync<string>(Arg.Any<string>(), Arg.Any<object?>()).Returns("key");
        _transaction.When(t => t.DisposeAsync().AsTask()).Do(_ => throw new IOException());
        _imageStore.DeleteAsync(Arg.Any<string>()).Returns(Task.FromException(new IOException()));

        await _command.ExecuteAsync(_productId, _imageId);

        await _transaction.Received().CommitAsync();
        await _imageStore.Received().DeleteAsync(Arg.Any<string>());
    }
}

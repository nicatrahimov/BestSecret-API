using BestSecret.Logging;
using System.Collections.Immutable;
using BestSecret.Products.Exceptions;
using BestSecret.Products.Implementation.Commands;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace BestSecret.Products.Tests.Commands;

public sealed class AddProductImagesCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IImageStore _imageStore = Substitute.For<IImageStore>();
    private readonly Guid _productId = Guid.CreateVersion7();
    private readonly AddProductImagesCommand _command;

    public AddProductImagesCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _transaction.QuerySingleOrDefaultAsync<Guid?>(Arg.Any<string>(), Arg.Any<object?>()).Returns(_productId);
        _transaction.QuerySingleOrDefaultAsync<int>(Arg.Any<string>(), Arg.Any<object?>()).Returns(2);
        _command = new AddProductImagesCommand(_transactionFactory, _imageStore, Substitute.For<IBestSecretLogger>());
    }

    private ImmutableList<Stream> Files(int count) =>
        Enumerable.Range(0, count).Select(_ => (Stream)new MemoryStream()).ToImmutableList();

    [Fact]
    public async Task Saves_every_file_then_inserts_rows_after_the_existing_images()
    {
        var first = Files(1)[0];
        var second = Files(1)[0];
        _imageStore.SaveAsync(first, $"products/{_productId}").Returns(new StoredImageModel("products/p/a", 1600, 1200));
        _imageStore.SaveAsync(second, $"products/{_productId}").Returns(new StoredImageModel("products/p/b", 800, 800));
        var sortOrders = new List<int>();
        await _transaction.ExecuteAsync(
            Arg.Is<string>(s => s.StartsWith("INSERT INTO product_images")),
            Arg.Do<object?>(p => sortOrders.Add((int)p!.GetType().GetProperty("sortOrder")!.GetValue(p)!)));

        var result = await _command.ExecuteAsync(_productId, [first, second]);

        Assert.Equal([2, 3], sortOrders);
        Assert.Equal(["products/p/a", "products/p/b"], result.Select(i => i.FileKey));
        Assert.Equal([(1600, 1200), (800, 800)], result.Select(i => (i.Width, i.Height)));
        Assert.All(result, i => Assert.Null(i.AltAz));
        Assert.Equal(2, result.Select(i => i.Id).Distinct().Count());
        await _transaction.Received(1).CommitAsync();
        await _imageStore.DidNotReceive().DeleteAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task A_failing_second_file_deletes_the_first_and_inserts_nothing()
    {
        var files = Files(2);
        _imageStore.SaveAsync(files[0], Arg.Any<string>()).Returns(new StoredImageModel("products/p/a", 10, 10));
        _imageStore.SaveAsync(files[1], Arg.Any<string>()).ThrowsAsync(new InvalidImageException("bad"));

        await Assert.ThrowsAsync<InvalidImageException>(() => _command.ExecuteAsync(_productId, files));

        await _imageStore.Received(1).DeleteAsync("products/p/a");
        await _imageStore.Received(1).DeleteAsync(Arg.Any<string>());
        await _transaction.DidNotReceive().ExecuteAsync(
            Arg.Is<string>(s => s.StartsWith("INSERT INTO product_images")), Arg.Any<object?>());
        await _transaction.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task A_database_failure_deletes_every_saved_file_and_rethrows()
    {
        var files = Files(2);
        _imageStore.SaveAsync(files[0], Arg.Any<string>()).Returns(new StoredImageModel("products/p/a", 10, 10));
        _imageStore.SaveAsync(files[1], Arg.Any<string>()).Returns(new StoredImageModel("products/p/b", 10, 10));
        _transaction.ExecuteAsync(Arg.Is<string>(s => s.StartsWith("INSERT INTO product_images")), Arg.Any<object?>())
            .ThrowsAsync(new InvalidOperationException("db down"));
        _imageStore.DeleteAsync("products/p/a").ThrowsAsync(new IOException());

        await Assert.ThrowsAsync<InvalidOperationException>(() => _command.ExecuteAsync(_productId, files));

        await _imageStore.Received(1).DeleteAsync("products/p/a");
        await _imageStore.Received(1).DeleteAsync("products/p/b");
    }

    [Fact]
    public async Task Unknown_product_throws_not_found_before_saving_any_file()
    {
        _transaction.QuerySingleOrDefaultAsync<Guid?>(Arg.Any<string>(), Arg.Any<object?>()).Returns((Guid?)null);

        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(() => _command.ExecuteAsync(_productId, Files(1)));

        Assert.Equal(_productId, exception.ProductId);
        await _imageStore.DidNotReceive().SaveAsync(Arg.Any<Stream>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Ambiguous_commit_keeps_files()
    {
        _imageStore.SaveAsync(Arg.Any<Stream>(), Arg.Any<string>()).Returns(new StoredImageModel("products/key", 5, 6));
        _transaction.CommitAsync().Returns(Task.FromException(new IOException()));
        await Assert.ThrowsAsync<IOException>(() => _command.ExecuteAsync(_productId, Files(1)));
        await _imageStore.DidNotReceive().DeleteAsync(Arg.Any<string>());
    }
}

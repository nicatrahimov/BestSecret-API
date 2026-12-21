using BestSecret.Logging;
using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Implementation.Commands;
using BestSecret.Categories.Implementation.Commands.Rows;
using BestSecret.Products.Commands;
using BestSecret.Sql.Transactions;
using BestSecret.Storage;
using NSubstitute;

namespace BestSecret.Categories.Tests.Commands;

public sealed class DeleteCategoryCommandTests
{
    private readonly Guid _id = Guid.CreateVersion7();
    private readonly Guid _parentId = Guid.CreateVersion7();
    private readonly Guid _firstProduct = Guid.CreateVersion7();
    private readonly Guid _secondProduct = Guid.CreateVersion7();
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IImageStore _imageStore = Substitute.For<IImageStore>();
    private readonly IRebuildProductsSearchTextCommand _rebuild = Substitute.For<IRebuildProductsSearchTextCommand>();
    private readonly DeleteCategoryCommand _command;

    public DeleteCategoryCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _transaction.QueryAsync<Guid>(Arg.Any<string>(), Arg.Any<object?>())
            .Returns(ImmutableList.Create(_firstProduct, _secondProduct));
        _transaction.QuerySingleOrDefaultAsync<int>(Arg.Any<string>(), Arg.Any<object?>()).Returns(0);
        _command = new DeleteCategoryCommand(_transactionFactory, _imageStore, _rebuild, Substitute.For<IBestSecretLogger>());
    }

    private void IsSubcategory() =>
        _transaction.QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(new ParentRow(_parentId));

    private void IsTopLevel() =>
        _transaction.QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(new ParentRow(null));

    private List<string> Statements() =>
        _transaction.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync))
            .Select(c => (string)c.GetArguments()[0]!)
            .ToList();

    private JsonElement ParametersOf(string sqlPart)
    {
        var call = _transaction.ReceivedCalls().Single(c =>
            c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync) && ((string)c.GetArguments()[0]!).Contains(sqlPart));

        return JsonSerializer.SerializeToElement(call.GetArguments()[1]);
    }

    [Fact]
    public async Task Unknown_id_throws_not_found_without_writing()
    {
        _transaction.QuerySingleOrDefaultAsync<ParentRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns((ParentRow?)null);

        var exception = await Assert.ThrowsAsync<CategoryNotFoundException>(() => _command.ExecuteAsync(_id));

        Assert.Equal(_id, exception.CategoryId);
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().CommitAsync();
        await _rebuild.DidNotReceive().ExecuteAsync(Arg.Any<ImmutableList<Guid>>());
        await _imageStore.DidNotReceive().DeleteFolderAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Subcategory_moves_links_to_the_parent_then_deletes_the_row()
    {
        IsSubcategory();

        await _command.ExecuteAsync(_id);

        var statements = Statements();
        Assert.Equal(2, statements.Count);
        Assert.Contains("INSERT INTO product_categories", statements[0]);
        Assert.Contains("ON CONFLICT DO NOTHING", statements[0]);
        Assert.StartsWith("DELETE FROM categories", statements[1]);
        var move = ParametersOf("INSERT INTO product_categories");
        Assert.Equal(_id, move.GetProperty("id").GetGuid());
        Assert.Equal(_parentId, move.GetProperty("parentId").GetGuid());
        Assert.Equal(_id, ParametersOf("DELETE FROM categories").GetProperty("id").GetGuid());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Subcategory_does_not_check_the_only_category_rule()
    {
        IsSubcategory();

        await _command.ExecuteAsync(_id);

        await _transaction.DidNotReceive().QuerySingleOrDefaultAsync<int>(Arg.Any<string>(), Arg.Any<object?>());
    }

    [Fact]
    public async Task Top_level_with_active_products_that_have_no_other_category_is_a_conflict()
    {
        IsTopLevel();
        _transaction.QuerySingleOrDefaultAsync<int>(Arg.Any<string>(), Arg.Any<object?>()).Returns(3);

        var exception = await Assert.ThrowsAsync<CategoryConflictException>(() => _command.ExecuteAsync(_id));

        Assert.Equal("The category is the only category of 3 active products.", exception.Message);
        Assert.Equal(3, exception.Extensions["productCount"]);
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().CommitAsync();
        await _rebuild.DidNotReceive().ExecuteAsync(Arg.Any<ImmutableList<Guid>>());
        await _imageStore.DidNotReceive().DeleteFolderAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Top_level_checks_only_active_products_with_no_other_category()
    {
        IsTopLevel();

        await _command.ExecuteAsync(_id);

        var call = _transaction.ReceivedCalls().Single(c =>
            c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QuerySingleOrDefaultAsync) && c.GetMethodInfo().GetGenericArguments()[0] == typeof(int));
        var sql = (string)call.GetArguments()[0]!;
        Assert.Contains("p.is_active", sql);
        Assert.Contains("NOT EXISTS", sql);
        Assert.Equal(_id, JsonSerializer.SerializeToElement(call.GetArguments()[1]).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Top_level_appends_children_to_the_top_level_then_deletes_the_row()
    {
        IsTopLevel();

        await _command.ExecuteAsync(_id);

        var statements = Statements();
        Assert.Equal(2, statements.Count);
        Assert.Contains("UPDATE categories", statements[0]);
        Assert.Contains("parent_id = NULL", statements[0]);
        Assert.StartsWith("DELETE FROM categories", statements[1]);
        Assert.Equal(_id, ParametersOf("UPDATE categories").GetProperty("id").GetGuid());
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Collects_the_linked_product_ids_before_any_change()
    {
        IsTopLevel();

        await _command.ExecuteAsync(_id);

        var calls = _transaction.ReceivedCalls().Select(c => c.GetMethodInfo().Name).ToList();
        var collect = _transaction.ReceivedCalls().Single(c =>
            c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QueryAsync));
        Assert.Contains("parent_id = @id", (string)collect.GetArguments()[0]!);
        Assert.True(calls.IndexOf(nameof(IBestSecretTransaction.QueryAsync)) < calls.IndexOf(nameof(IBestSecretTransaction.ExecuteAsync)));
    }

    [Fact]
    public async Task After_the_commit_rebuilds_the_collected_products_then_deletes_the_image_folder()
    {
        IsSubcategory();

        await _command.ExecuteAsync(_id);

        Received.InOrder(() =>
        {
            _transaction.CommitAsync();
            _rebuild.ExecuteAsync(Arg.Is<ImmutableList<Guid>>(ids => ids.SequenceEqual(new[] { _firstProduct, _secondProduct })));
            _imageStore.DeleteFolderAsync($"categories/{_id}");
        });
    }

    [Fact]
    public async Task A_failed_delete_rebuilds_nothing_and_keeps_the_images()
    {
        IsTopLevel();
        _transaction.ExecuteAsync(Arg.Is<string>(s => s.StartsWith("DELETE")), Arg.Any<object?>())
            .Returns<int>(_ => throw new InvalidOperationException("boom"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _command.ExecuteAsync(_id));

        await _transaction.DidNotReceive().CommitAsync();
        await _rebuild.DidNotReceive().ExecuteAsync(Arg.Any<ImmutableList<Guid>>());
        await _imageStore.DidNotReceive().DeleteFolderAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Confirmed_delete_survives_disposal_and_cleanup_failures()
    {
        IsTopLevel();
        _rebuild.ExecuteAsync(Arg.Any<ImmutableList<Guid>>()).Returns(Task.FromException<int>(new IOException()));
        _transaction.When(t => t.DisposeAsync().AsTask()).Do(_ => throw new IOException());
        _imageStore.DeleteFolderAsync(Arg.Any<string>()).Returns(Task.FromException(new IOException()));

        await _command.ExecuteAsync(_id);

        await _transaction.Received().CommitAsync();
        await _imageStore.Received().DeleteFolderAsync(Arg.Any<string>());
    }
}

using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Categories.Exceptions;
using BestSecret.Categories.Implementation.Commands;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Categories.Tests.Commands;

public sealed class ReorderCategoriesCommandTests
{
    private readonly Guid _parentId = Guid.CreateVersion7();
    private readonly Guid _a = Guid.CreateVersion7();
    private readonly Guid _b = Guid.CreateVersion7();
    private readonly Guid _c = Guid.CreateVersion7();
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly ReorderCategoriesCommand _command;

    public ReorderCategoriesCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _transaction.QueryAsync<Guid>(Arg.Any<string>(), Arg.Any<object?>()).Returns(ImmutableList.Create(_a, _b, _c));
        _command = new ReorderCategoriesCommand(_transactionFactory);
    }

    private async Task AssertRejectedAsync(Guid? parentId, params Guid[] orderedIds)
    {
        var exception = await Assert.ThrowsAsync<CategoryValidationException>(() => _command.ExecuteAsync(parentId, [.. orderedIds]));

        Assert.Equal(["orderedIds"], exception.Errors.Keys);
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Sets_sort_order_to_the_list_index()
    {
        await _command.ExecuteAsync(_parentId, [_c, _a, _b]);

        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync));
        var parameters = JsonSerializer.SerializeToElement(call.GetArguments()[1]);
        Assert.Equal([_c, _a, _b], parameters.GetProperty("ids").EnumerateArray().Select(e => e.GetGuid()));
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Reads_the_children_of_the_given_parent()
    {
        await _command.ExecuteAsync(_parentId, [_a, _b, _c]);

        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QueryAsync));
        Assert.Equal(_parentId, JsonSerializer.SerializeToElement(call.GetArguments()[1]).GetProperty("parentId").GetGuid());
    }

    [Fact]
    public async Task Top_level_reorder_reads_with_a_null_parent()
    {
        await _command.ExecuteAsync(null, [_a, _b, _c]);

        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QueryAsync));
        Assert.Equal(JsonValueKind.Null, JsonSerializer.SerializeToElement(call.GetArguments()[1]).GetProperty("parentId").ValueKind);
    }

    [Fact]
    public Task A_foreign_id_is_rejected() => AssertRejectedAsync(_parentId, _a, _b, Guid.CreateVersion7());

    [Fact]
    public Task A_missing_id_is_rejected() => AssertRejectedAsync(_parentId, _a, _b);

    [Fact]
    public Task An_extra_id_is_rejected() => AssertRejectedAsync(_parentId, _a, _b, _c, Guid.CreateVersion7());

    [Fact]
    public Task A_duplicate_id_is_rejected() => AssertRejectedAsync(_parentId, _a, _b, _b);

    [Fact]
    public Task An_empty_list_is_rejected_when_there_are_children() => AssertRejectedAsync(_parentId);

    [Fact]
    public async Task An_empty_list_for_a_category_without_children_writes_nothing()
    {
        _transaction.QueryAsync<Guid>(Arg.Any<string>(), Arg.Any<object?>()).Returns(ImmutableList<Guid>.Empty);

        await _command.ExecuteAsync(_parentId, []);

        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
    }
}

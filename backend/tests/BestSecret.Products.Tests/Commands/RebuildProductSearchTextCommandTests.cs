using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Products.Commands;
using BestSecret.Products.Implementation.Commands;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Products.Tests.Commands;

public sealed class RebuildProductSearchTextCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly IRebuildProductsSearchTextCommand _rebuildProducts = Substitute.For<IRebuildProductsSearchTextCommand>();
    private readonly Guid _categoryId = Guid.CreateVersion7();
    private readonly Guid _first = Guid.CreateVersion7();
    private readonly Guid _second = Guid.CreateVersion7();
    private readonly RebuildProductSearchTextCommand _command;

    public RebuildProductSearchTextCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _command = new RebuildProductSearchTextCommand(_transactionFactory, _rebuildProducts);
    }

    [Fact]
    public async Task Selects_by_the_category_or_its_children()
    {
        await _command.ExecuteAsync(_categoryId);

        var call = _transaction.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QueryAsync));
        Assert.Contains("parent_id = @categoryId", (string)call.GetArguments()[0]!);
        Assert.Equal(_categoryId, JsonSerializer.SerializeToElement(call.GetArguments()[1]).GetProperty("categoryId").GetGuid());
    }

    [Fact]
    public async Task Delegates_the_found_ids_and_returns_the_rebuilt_count()
    {
        _transaction.QueryAsync<Guid>(Arg.Any<string>(), Arg.Any<object?>()).Returns(ImmutableList.Create(_first, _second));
        _rebuildProducts.ExecuteAsync(Arg.Any<ImmutableList<Guid>>()).Returns(2);

        var count = await _command.ExecuteAsync(_categoryId);

        Assert.Equal(2, count);
        await _rebuildProducts.Received(1).ExecuteAsync(Arg.Is<ImmutableList<Guid>>(ids => ids.SequenceEqual(new[] { _first, _second })));
    }
}

using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Common.Implementation.Text;
using BestSecret.Products.Implementation.Commands;
using BestSecret.Products.Implementation.Commands.Rows;
using BestSecret.Products.Implementation.Composers;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Products.Tests.Commands;

public sealed class RebuildProductSearchTextCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly Guid _categoryId = Guid.CreateVersion7();
    private readonly Guid _first = Guid.CreateVersion7();
    private readonly Guid _second = Guid.CreateVersion7();
    private readonly RebuildProductSearchTextCommand _command;

    public RebuildProductSearchTextCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _command = new RebuildProductSearchTextCommand(
            _transactionFactory, new ProductSearchTextComposer(new SearchTextBuilder()));
    }

    private void Linked(params Guid[] ids) =>
        _transaction.QueryAsync<Guid>(Arg.Any<string>(), Arg.Any<object?>()).Returns(ids.ToImmutableList());

    private void Products(params SearchProductRow[] rows) =>
        _transaction.QueryAsync<SearchProductRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(rows.ToImmutableList());

    private void Categories(params SearchCategoryRow[] rows) =>
        _transaction.QueryAsync<SearchCategoryRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(rows.ToImmutableList());

    private void Variants(params SearchVariantRow[] rows) =>
        _transaction.QueryAsync<SearchVariantRow>(Arg.Any<string>(), Arg.Any<object?>()).Returns(rows.ToImmutableList());

    private Dictionary<Guid, string> Updated() =>
        _transaction.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.ExecuteAsync))
            .Select(c => JsonSerializer.SerializeToElement(c.GetArguments()[1]))
            .ToDictionary(p => p.GetProperty("id").GetGuid(), p => p.GetProperty("searchText").GetString()!);

    [Fact]
    public async Task Recomputes_products_of_the_category_and_its_children_and_returns_the_count()
    {
        Linked(_first, _second);
        Products(
            new SearchProductRow(_first, "Chanel", "Ətir", "Perfume"),
            new SearchProductRow(_second, "Dior", "Qırmızı", "Red"));
        Categories(
            new SearchCategoryRow(_first, "Yeni", "Renamed", "Ətirlər", "Perfumes"),
            new SearchCategoryRow(_second, "Alt", "Child", null, null));
        Variants(
            new SearchVariantRow(_first, "50 ml", null, null, "R1"),
            new SearchVariantRow(_first, "100 ml", null, null, null));

        var count = await _command.ExecuteAsync(_categoryId);

        Assert.Equal(2, count);
        var updated = Updated();
        Assert.Equal("chanel etir perfume 50 ml r1 100 ml yeni renamed etirler perfumes", updated[_first]);
        Assert.Equal("dior qirmizi red alt child", updated[_second]);
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Selects_by_the_category_or_its_children()
    {
        Linked();

        await _command.ExecuteAsync(_categoryId);

        var call = _transaction.ReceivedCalls().First(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QueryAsync));
        Assert.Contains("parent_id = @categoryId", (string)call.GetArguments()[0]!);
        Assert.Equal(_categoryId, JsonSerializer.SerializeToElement(call.GetArguments()[1]).GetProperty("categoryId").GetGuid());
    }

    [Fact]
    public async Task No_linked_products_returns_zero_without_further_queries()
    {
        Linked();

        var count = await _command.ExecuteAsync(_categoryId);

        Assert.Equal(0, count);
        await _transaction.DidNotReceive().QueryAsync<SearchProductRow>(Arg.Any<string>(), Arg.Any<object?>());
        await _transaction.DidNotReceive().ExecuteAsync(Arg.Any<string>(), Arg.Any<object?>());
    }
}

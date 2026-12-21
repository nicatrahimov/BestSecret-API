using System.Collections.Immutable;
using System.Text.Json;
using BestSecret.Common.Implementation.Text;
using BestSecret.Products.Implementation.Commands;
using BestSecret.Products.Implementation.Commands.Rows;
using BestSecret.Products.Implementation.Composers;
using BestSecret.Sql.Transactions;
using NSubstitute;

namespace BestSecret.Products.Tests.Commands;

public sealed class RebuildProductsSearchTextCommandTests
{
    private readonly IBestSecretTransactionFactory _transactionFactory = Substitute.For<IBestSecretTransactionFactory>();
    private readonly IBestSecretTransaction _transaction = Substitute.For<IBestSecretTransaction>();
    private readonly Guid _first = Guid.CreateVersion7();
    private readonly Guid _second = Guid.CreateVersion7();
    private readonly RebuildProductsSearchTextCommand _command;

    public RebuildProductsSearchTextCommandTests()
    {
        _transactionFactory.BeginAsync().Returns(_transaction);
        _command = new RebuildProductsSearchTextCommand(
            _transactionFactory, new ProductSearchTextComposer(new SearchTextBuilder()));
    }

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
    public async Task Recomputes_the_given_products_and_returns_the_count()
    {
        Products(
            new SearchProductRow(_first, "Chanel", "Ətir", "Perfume"),
            new SearchProductRow(_second, "Dior", "Qırmızı", "Red"));
        Categories(
            new SearchCategoryRow(_first, "Yeni", "Renamed", "Ətirlər", "Perfumes"),
            new SearchCategoryRow(_second, "Alt", "Child", null, null));
        Variants(
            new SearchVariantRow(_first, "50 ml", null, null, "R1"),
            new SearchVariantRow(_first, "100 ml", null, null, null));

        var count = await _command.ExecuteAsync([_first, _second]);

        Assert.Equal(2, count);
        var updated = Updated();
        Assert.Equal("chanel etir perfume 50 ml r1 100 ml yeni renamed etirler perfumes", updated[_first]);
        Assert.Equal("dior qirmizi red alt child", updated[_second]);
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Loads_products_categories_and_variants_by_the_given_ids()
    {
        Products();
        Categories();
        Variants();

        await _command.ExecuteAsync([_first, _second]);

        var queries = _transaction.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(IBestSecretTransaction.QueryAsync))
            .Select(c => JsonSerializer.SerializeToElement(c.GetArguments()[1]).GetProperty("ids").EnumerateArray().Select(e => e.GetGuid()).ToList())
            .ToList();
        Assert.Equal(3, queries.Count);
        Assert.All(queries, ids => Assert.Equal([_first, _second], ids));
    }

    [Fact]
    public async Task No_ids_returns_zero_without_opening_a_transaction()
    {
        var count = await _command.ExecuteAsync([]);

        Assert.Equal(0, count);
        await _transactionFactory.DidNotReceive().BeginAsync();
    }

    [Fact]
    public async Task Locks_before_reading_search_inputs()
    {
        Products();
        Categories();
        Variants();
        await _command.ExecuteAsync([_first]);
        Assert.Equal(nameof(IBestSecretTransaction.LockCatalogAsync), _transaction.ReceivedCalls().First().GetMethodInfo().Name);
    }
}

using System.Collections.Immutable;
using BestSecret.Products.Implementation.Builders;
using BestSecret.Products.Implementation.Queries;
using BestSecret.Products.Models;
using BestSecret.Sql.Queries;
using NSubstitute;

namespace BestSecret.Products.Tests.Queries;

public sealed class GetAdminProductPageQueryTests
{
    private readonly IBestSecretSingleOrDefaultQuery<int> _countQuery = Substitute.For<IBestSecretSingleOrDefaultQuery<int>>();
    private readonly IBestSecretQuery<AdminProductListItemModel> _itemsQuery = Substitute.For<IBestSecretQuery<AdminProductListItemModel>>();
    private readonly IAdminProductSqlBuilder _sqlBuilder = Substitute.For<IAdminProductSqlBuilder>();
    private readonly GetAdminProductPageQuery _query;

    public GetAdminProductPageQueryTests()
    {
        _sqlBuilder.NeedsAttentionExpression.Returns("NEEDS");
        _sqlBuilder.BuildWhere(Arg.Any<AdminProductFilterModel>())
            .Returns((" AND WHERE_PART", new Dictionary<string, object?> { ["t0"] = "x" }));
        _itemsQuery.QueryAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(ImmutableList<AdminProductListItemModel>.Empty);
        _query = new GetAdminProductPageQuery(_countQuery, _itemsQuery, _sqlBuilder);
    }

    private AdminProductFilterModel Filter(int page, int pageSize) => new(null, AdminProductStatus.All, null, null, page, pageSize);

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(-5, 500, 1, 100)]
    [InlineData(3, 25, 3, 25)]
    public async Task Page_and_page_size_are_clamped_and_returned(int page, int pageSize, int expectedPage, int expectedSize)
    {
        _countQuery.QueryAsync(Arg.Any<string>(), Arg.Any<object?>()).Returns(7);

        var result = await _query.QueryAsync(Filter(page, pageSize));

        Assert.Equal((expectedPage, expectedSize, 7), (result.Page, result.PageSize, result.TotalCount));
    }

    [Fact]
    public async Task Count_and_items_use_the_same_where_and_the_items_page_by_limit_and_offset()
    {
        string? countSql = null;
        string? itemsSql = null;
        object? itemsParameters = null;
        await _countQuery.QueryAsync(Arg.Do<string>(s => countSql = s), Arg.Any<object?>());
        _itemsQuery.QueryAsync(Arg.Do<string>(s => itemsSql = s), Arg.Do<object?>(p => itemsParameters = p))
            .Returns(ImmutableList<AdminProductListItemModel>.Empty);

        await _query.QueryAsync(Filter(3, 20));

        Assert.Contains("COUNT(*)", countSql);
        Assert.Contains("WHERE_PART", countSql);
        Assert.Contains("WHERE_PART", itemsSql);
        Assert.Contains("NEEDS", itemsSql);
        Assert.Contains("ORDER BY p.updated_at DESC, p.id", itemsSql);
        var parameters = Assert.IsType<Dictionary<string, object?>>(itemsParameters);
        Assert.Equal(20, parameters["limit"]);
        Assert.Equal(40L, parameters["offset"]);
        Assert.Equal("x", parameters["t0"]);
    }
}

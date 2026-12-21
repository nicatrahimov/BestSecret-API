using System.Collections.Immutable;
using BestSecret.Products.Implementation.Queries;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;
using BestSecret.Sql.Queries;
using NSubstitute;

namespace BestSecret.Products.Tests.Queries;

public sealed class GetDashboardQueryTests
{
    private readonly IBestSecretSingleOrDefaultQuery<DashboardCountsRow> _counts = Substitute.For<IBestSecretSingleOrDefaultQuery<DashboardCountsRow>>();
    private readonly IBestSecretQuery<CategoryProductCountModel> _categories = Substitute.For<IBestSecretQuery<CategoryProductCountModel>>();

    [Fact]
    public async Task Missing_counts_are_an_error()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => new GetDashboardQuery(_counts, _categories).QueryAsync());
    }

    [Fact]
    public async Task Maps_counts_and_category_breakdown()
    {
        _counts.QueryAsync(Arg.Any<string>()).Returns(new DashboardCountsRow(20, 12, 4, 5, 6, 7));
        var categories = ImmutableList.Create(new CategoryProductCountModel(Guid.CreateVersion7(), "Ad", "Name", 8));
        _categories.QueryAsync(Arg.Any<string>()).Returns(categories);
        var result = await new GetDashboardQuery(_counts, _categories).QueryAsync();
        Assert.Equal(new DashboardModel(20, 12, 4, 5, 6, 7, categories), result);
    }
}

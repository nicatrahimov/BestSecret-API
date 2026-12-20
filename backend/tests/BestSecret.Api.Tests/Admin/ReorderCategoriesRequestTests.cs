using BestSecret.Api.Features.Admin.Categories.Requests;

namespace BestSecret.Api.Tests.Admin;

public sealed class ReorderCategoriesRequestTests
{
    [Fact]
    public void Maps_the_parent_and_the_ordered_ids()
    {
        var parent = Guid.CreateVersion7();
        var ids = new List<Guid> { Guid.CreateVersion7(), Guid.CreateVersion7() };

        var request = new ReorderCategoriesRequest { ParentId = parent, OrderedIds = ids };

        Assert.Equal(parent, request.ParentId);
        Assert.Equal(ids, request.ToOrderedIds());
    }

    [Fact]
    public void Missing_ids_map_to_an_empty_list() =>
        Assert.Empty(new ReorderCategoriesRequest().ToOrderedIds());
}

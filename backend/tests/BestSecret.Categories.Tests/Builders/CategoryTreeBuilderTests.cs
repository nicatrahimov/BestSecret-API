using BestSecret.Categories.Implementation.Builders;
using BestSecret.Categories.Implementation.Queries.Rows;

namespace BestSecret.Categories.Tests.Builders;

public sealed class CategoryTreeBuilderTests
{
    private readonly CategoryTreeBuilder _builder = new(new TreeAssembler());

    private CategoryRow Row(Guid id, Guid? parentId, string name, int productCount = 0) =>
        new(id, parentId, name, name + " en", name.ToLowerInvariant(), name.ToLowerInvariant() + "-en", null, productCount);

    [Fact]
    public void No_rows_gives_an_empty_tree()
    {
        Assert.Empty(_builder.Build([]));
    }

    [Fact]
    public void Roots_keep_the_row_order()
    {
        var tree = _builder.Build([Row(Guid.NewGuid(), null, "B"), Row(Guid.NewGuid(), null, "A")]);

        Assert.Equal(["B", "A"], tree.Select(n => n.NameAz));
    }

    [Fact]
    public void Children_are_nested_under_their_parent_in_sibling_order()
    {
        var parent = Guid.NewGuid();
        var other = Guid.NewGuid();

        var tree = _builder.Build(
        [
            Row(parent, null, "Parent"),
            Row(other, null, "Other"),
            Row(Guid.NewGuid(), parent, "Second"),
            Row(Guid.NewGuid(), parent, "First")
        ]);

        Assert.Equal(["Parent", "Other"], tree.Select(n => n.NameAz));
        Assert.Equal(["Second", "First"], tree[0].Children.Select(n => n.NameAz));
        Assert.Empty(tree[1].Children);
    }

    [Fact]
    public void Grandchildren_are_nested_recursively()
    {
        var root = Guid.NewGuid();
        var child = Guid.NewGuid();

        var tree = _builder.Build([Row(root, null, "Root"), Row(child, root, "Child"), Row(Guid.NewGuid(), child, "Leaf")]);

        Assert.Equal("Leaf", tree[0].Children[0].Children[0].NameAz);
    }

    [Fact]
    public void Rows_whose_parent_is_missing_are_not_in_the_tree()
    {
        var tree = _builder.Build([Row(Guid.NewGuid(), null, "Root"), Row(Guid.NewGuid(), Guid.NewGuid(), "Orphan")]);

        Assert.Equal(["Root"], tree.Select(n => n.NameAz));
        Assert.Empty(tree[0].Children);
    }

    [Fact]
    public void Row_fields_are_copied_to_the_node()
    {
        var id = Guid.NewGuid();

        var node = _builder.Build([new CategoryRow(id, null, "Ətir", "Perfume", "etir", "perfume", "img/c", 7)]).Single();

        Assert.Equal((id, "Ətir", "Perfume", "etir", "perfume", "img/c", 7), (node.Id, node.NameAz, node.NameEn, node.SlugAz, node.SlugEn, node.ImageKey, node.ProductCount));
    }
}

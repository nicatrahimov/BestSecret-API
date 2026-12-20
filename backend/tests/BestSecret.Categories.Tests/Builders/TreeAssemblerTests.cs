using System.Collections.Immutable;
using BestSecret.Categories.Implementation.Builders;

namespace BestSecret.Categories.Tests.Builders;

public sealed class TreeAssemblerTests
{
    private ImmutableList<TreeItemNode> Assemble(params TreeItem[] items) =>
        new TreeAssembler().Assemble<TreeItem, TreeItemNode>(items, i => i.Id, i => i.ParentId, (i, children) => new TreeItemNode(i.Name, children));

    [Fact]
    public void Nests_rows_under_their_parent_and_keeps_sibling_order()
    {
        var root = Guid.NewGuid();
        var child = Guid.NewGuid();

        var tree = Assemble(
            new TreeItem(root, null, "Root"),
            new TreeItem(Guid.NewGuid(), root, "B"),
            new TreeItem(child, root, "A"),
            new TreeItem(Guid.NewGuid(), child, "Leaf"));

        Assert.Equal(["B", "A"], tree.Single().Children.Select(n => n.Name));
        Assert.Equal("Leaf", tree.Single().Children[1].Children.Single().Name);
    }

    [Fact]
    public void Rows_with_an_unknown_parent_are_dropped()
    {
        var tree = Assemble(new TreeItem(Guid.NewGuid(), Guid.NewGuid(), "Orphan"));

        Assert.Empty(tree);
    }

    [Fact]
    public void No_rows_gives_an_empty_tree()
    {
        Assert.Empty(Assemble());
    }
}

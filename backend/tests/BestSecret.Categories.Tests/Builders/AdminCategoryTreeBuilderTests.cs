using BestSecret.Categories.Implementation.Builders;
using BestSecret.Categories.Implementation.Queries.Rows;

namespace BestSecret.Categories.Tests.Builders;

public sealed class AdminCategoryTreeBuilderTests
{
    private readonly AdminCategoryTreeBuilder _builder = new(new TreeAssembler());

    private AdminCategoryRow Row(Guid id, Guid? parentId, string name, bool isActive = true, int sortOrder = 0, int productCount = 0) =>
        new(id, parentId, name, name + " en", name.ToLowerInvariant(), name.ToLowerInvariant() + "-en", null, isActive, sortOrder, productCount);

    [Fact]
    public void Inactive_categories_are_kept_in_the_tree()
    {
        var parent = Guid.NewGuid();

        var tree = _builder.Build([Row(parent, null, "Parent", isActive: false), Row(Guid.NewGuid(), parent, "Child", isActive: false)]);

        Assert.False(tree.Single().IsActive);
        Assert.False(tree.Single().Children.Single().IsActive);
    }

    [Fact]
    public void Children_are_nested_in_row_order()
    {
        var parent = Guid.NewGuid();

        var tree = _builder.Build([Row(parent, null, "Parent"), Row(Guid.NewGuid(), parent, "Second"), Row(Guid.NewGuid(), parent, "First")]);

        Assert.Equal(["Second", "First"], tree.Single().Children.Select(n => n.NameAz));
    }

    [Fact]
    public void Row_fields_are_copied_to_the_node()
    {
        var id = Guid.NewGuid();
        var parentId = Guid.NewGuid();

        var tree = _builder.Build(
        [
            Row(parentId, null, "P"),
            new AdminCategoryRow(id, parentId, "Ətir", "Perfume", "etir", "perfume", "img/c", false, 3, 7)
        ]);

        var node = tree.Single().Children.Single();
        Assert.Equal(
            (id, parentId, "Ətir", "Perfume", "etir", "perfume", "img/c", false, 3, 7),
            (node.Id, node.ParentId, node.NameAz, node.NameEn, node.SlugAz, node.SlugEn, node.ImageKey, node.IsActive, node.SortOrder, node.ProductCount));
    }

    [Fact]
    public void Rows_whose_parent_is_missing_are_not_in_the_tree()
    {
        var tree = _builder.Build([Row(Guid.NewGuid(), null, "Root"), Row(Guid.NewGuid(), Guid.NewGuid(), "Orphan")]);

        Assert.Equal(["Root"], tree.Select(n => n.NameAz));
    }
}

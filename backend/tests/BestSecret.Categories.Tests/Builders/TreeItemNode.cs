using System.Collections.Immutable;

namespace BestSecret.Categories.Tests.Builders;

public sealed record TreeItemNode(string Name, ImmutableList<TreeItemNode> Children);

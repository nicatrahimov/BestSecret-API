using BestSecret.Common.Exceptions;

namespace BestSecret.Categories.Exceptions;

/// <summary>A top-level category cannot be deleted while it is the only category of active products.</summary>
public sealed class CategoryConflictException(int productCount)
    : ConflictException(
        $"The category is the only category of {productCount} active products.",
        new Dictionary<string, object?> { ["productCount"] = productCount })
{
    public int ProductCount { get; } = productCount;
}

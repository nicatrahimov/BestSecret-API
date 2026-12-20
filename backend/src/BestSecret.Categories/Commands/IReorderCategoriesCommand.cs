using System.Collections.Immutable;

namespace BestSecret.Categories.Commands;

public interface IReorderCategoriesCommand
{
    /// <summary>
    /// Sets <c>sort_order</c> to the list index. The ids must be exactly the children of <paramref name="parentId"/>
    /// (the top-level categories when null), otherwise <see cref="Exceptions.CategoryValidationException"/> with key <c>orderedIds</c>.
    /// </summary>
    Task ExecuteAsync(Guid? parentId, ImmutableList<Guid> orderedIds);
}

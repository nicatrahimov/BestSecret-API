using BestSecret.Common.Exceptions;

namespace BestSecret.Categories.Exceptions;

public sealed class CategoryNotFoundException(Guid categoryId)
    : NotFoundException($"Category {categoryId} was not found.")
{
    public Guid CategoryId { get; } = categoryId;
}

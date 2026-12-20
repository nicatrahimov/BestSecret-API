namespace BestSecret.Categories.Commands;

public interface IDeleteCategoryCommand
{
    /// <summary>
    /// Deletes the category. A subcategory's product links move to its parent; the children of a top-level category
    /// become top-level, appended after the existing top-level categories. After the commit the search text of the
    /// affected products is rebuilt and the category's image folder is deleted.
    /// Throws <see cref="Exceptions.CategoryNotFoundException"/> for an unknown id and
    /// <see cref="Exceptions.CategoryConflictException"/> for a top-level category that is the only category of active products.
    /// </summary>
    Task ExecuteAsync(Guid categoryId);
}

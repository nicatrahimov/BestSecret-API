using BestSecret.Categories.Models;

namespace BestSecret.Categories.Commands;

public interface IUpdateCategoryCommand
{
    /// <summary>
    /// Updates the category. Throws <see cref="Exceptions.CategoryNotFoundException"/> for an unknown id and
    /// <see cref="Exceptions.CategoryValidationException"/> on invalid input; a failed update changes nothing.
    /// A moved category is appended after its new siblings.
    /// </summary>
    Task ExecuteAsync(Guid categoryId, UpdateCategoryModel model);
}

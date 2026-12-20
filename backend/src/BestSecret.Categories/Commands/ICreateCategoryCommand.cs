using BestSecret.Categories.Models;

namespace BestSecret.Categories.Commands;

public interface ICreateCategoryCommand
{
    /// <summary>Creates the category and returns its id. Throws <see cref="Exceptions.CategoryValidationException"/> on invalid input.</summary>
    Task<Guid> ExecuteAsync(CreateCategoryModel model);
}

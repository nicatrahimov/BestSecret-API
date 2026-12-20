using BestSecret.Categories.Models;

namespace BestSecret.Categories.Implementation.Validators;

internal interface ICreateCategoryValidator
{
    Dictionary<string, string[]> Validate(CreateCategoryModel model);
}

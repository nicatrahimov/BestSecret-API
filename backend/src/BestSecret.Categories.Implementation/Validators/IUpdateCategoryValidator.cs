using BestSecret.Categories.Models;

namespace BestSecret.Categories.Implementation.Validators;

internal interface IUpdateCategoryValidator
{
    Dictionary<string, string[]> Validate(UpdateCategoryModel model);
}

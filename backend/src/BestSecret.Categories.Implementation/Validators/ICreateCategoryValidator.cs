using BestSecret.Categories.Models;

namespace BestSecret.Categories.Implementation.Validators;

internal interface ICreateCategoryValidator
{
    Dictionary<string, string[]> Validate(CreateCategoryModel model);

    /// <summary>The name rules alone, for models other than <see cref="CreateCategoryModel"/>.</summary>
    Dictionary<string, string[]> ValidateNames(string? nameAz, string? nameEn);
}

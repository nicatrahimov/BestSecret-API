using BestSecret.Categories.Models;

namespace BestSecret.Categories.Implementation.Validators;

/// <summary>The checks that need no database. Keys are camelCase property names of the model.</summary>
internal sealed class CreateCategoryValidator : ICreateCategoryValidator
{
    private const int MaxNameLength = 100;

    public Dictionary<string, string[]> Validate(CreateCategoryModel model) => ValidateNames(model.NameAz, model.NameEn);

    public Dictionary<string, string[]> ValidateNames(string? nameAz, string? nameEn)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateName(errors, "nameAz", nameAz);
        ValidateName(errors, "nameEn", nameEn);

        return errors;
    }

    private void ValidateName(Dictionary<string, string[]> errors, string key, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            errors[key] = ["Name is required."];
        }
        else if (name.Trim().Length > MaxNameLength)
        {
            errors[key] = [$"Name must be at most {MaxNameLength} characters."];
        }
    }
}

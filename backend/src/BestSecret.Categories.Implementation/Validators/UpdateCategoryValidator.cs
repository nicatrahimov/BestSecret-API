using System.Text.RegularExpressions;
using BestSecret.Categories.Models;

namespace BestSecret.Categories.Implementation.Validators;

/// <summary>The checks that need no database. Keys are camelCase property names of the model.</summary>
internal sealed class UpdateCategoryValidator(ICreateCategoryValidator nameValidator) : IUpdateCategoryValidator
{
    private const int MaxSlugLength = 80;

    private static readonly Regex SlugFormat = new("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public Dictionary<string, string[]> Validate(UpdateCategoryModel model)
    {
        var errors = nameValidator.ValidateNames(model.NameAz, model.NameEn);
        ValidateSlug(errors, "slugAz", model.SlugAz);
        ValidateSlug(errors, "slugEn", model.SlugEn);

        return errors;
    }

    private void ValidateSlug(Dictionary<string, string[]> errors, string key, string? slug)
    {
        if (string.IsNullOrEmpty(slug))
        {
            errors[key] = ["Slug is required."];
        }
        else if (slug.Length > MaxSlugLength)
        {
            errors[key] = [$"Slug must be at most {MaxSlugLength} characters."];
        }
        else if (!SlugFormat.IsMatch(slug))
        {
            errors[key] = ["Slug may contain lowercase letters, digits and single hyphens."];
        }
    }
}

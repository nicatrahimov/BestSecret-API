namespace BestSecret.Categories.Implementation.Validators;

internal sealed class CategoryNameValidator : ICategoryNameValidator
{
    private const int MaxNameLength = 100;

    public void Validate(Dictionary<string, string[]> errors, string key, string? name)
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

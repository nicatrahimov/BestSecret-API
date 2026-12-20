namespace BestSecret.Categories.Implementation.Validators;

internal interface ICategoryNameValidator
{
    void Validate(Dictionary<string, string[]> errors, string key, string? name);
}

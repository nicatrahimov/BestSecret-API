namespace BestSecret.Categories.Exceptions;

/// <summary>Keys are camelCase property names of the model.</summary>
public sealed class CategoryValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("Category validation failed: " + string.Join(", ", errors.Keys))
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

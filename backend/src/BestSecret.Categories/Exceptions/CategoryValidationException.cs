using BestSecret.Common.Exceptions;

namespace BestSecret.Categories.Exceptions;

/// <summary>Keys are camelCase property names of the model.</summary>
public sealed class CategoryValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ValidationFailedException(errors, "Category validation failed: " + string.Join(", ", errors.Keys));

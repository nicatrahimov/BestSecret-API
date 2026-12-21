using BestSecret.Common.Exceptions;

namespace BestSecret.Admins.Exceptions;

/// <summary>Keys are camelCase property names of the request.</summary>
public sealed class AdminValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ValidationFailedException(errors, "Admin validation failed: " + string.Join(", ", errors.Keys));

using BestSecret.Common.Exceptions;

namespace BestSecret.Audiences.Exceptions;

public sealed class AudienceValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ValidationFailedException(errors, "Audience validation failed.");

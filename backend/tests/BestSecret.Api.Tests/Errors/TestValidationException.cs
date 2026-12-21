using BestSecret.Common.Exceptions;

namespace BestSecret.Api.Tests.Errors;

internal sealed class TestValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ValidationFailedException(errors, "invalid");

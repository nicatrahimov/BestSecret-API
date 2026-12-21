using BestSecret.Common.Exceptions;

namespace BestSecret.Api.Tests.Errors;

internal sealed class TestConflictException(IReadOnlyDictionary<string, object?> extensions)
    : ConflictException("Category has products.", extensions);

namespace BestSecret.Common.Exceptions;

/// <summary>Maps to 409. <see cref="Extensions"/> become members of the ProblemDetails body, e.g. <c>productCount</c>.</summary>
public abstract class ConflictException(string message, IReadOnlyDictionary<string, object?> extensions)
    : Exception(message)
{
    public IReadOnlyDictionary<string, object?> Extensions { get; } = extensions;
}

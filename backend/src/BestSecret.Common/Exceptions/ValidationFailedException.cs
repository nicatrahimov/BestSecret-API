namespace BestSecret.Common.Exceptions;

/// <summary>Maps to 400. Keys are camelCase request paths, e.g. <c>nameAz</c> or <c>variants[0].price</c>.</summary>
public abstract class ValidationFailedException(IReadOnlyDictionary<string, string[]> errors, string message)
    : Exception(message)
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

using BestSecret.Common.Exceptions;

namespace BestSecret.Storage;

public sealed class InvalidImageException(string message)
    : ValidationFailedException(new Dictionary<string, string[]> { ["files"] = [message] }, message);

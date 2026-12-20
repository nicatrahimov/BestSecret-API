namespace BestSecret.Common.Exceptions;

/// <summary>Maps to 404.</summary>
public abstract class NotFoundException(string message) : Exception(message);

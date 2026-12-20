namespace BestSecret.Logging;

public interface IBestSecretLogger
{
    void LogInformation(string? message, params object?[] args);
    void LogInformation(Exception exception, string message, params object?[] args);

    void LogWarning(string? message, params object?[] args);
    void LogWarning(Exception exception, string message, params object?[] args);

    void LogError(string? message, params object?[] args);
    void LogError(Exception exception, string message, params object?[] args);
}

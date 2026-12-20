using Microsoft.Extensions.Logging;

namespace BestSecret.Logging.Implementation;

internal sealed class AspNetCoreLogger(ILogger logger) : IBestSecretLogger
{
    public void LogInformation(string? message, params object?[] args)
    {
        logger.LogInformation(message, args);
    }

    public void LogInformation(Exception exception, string message, params object?[] args)
    {
        logger.LogInformation(exception, message, args);
    }

    public void LogWarning(string? message, params object?[] args)
    {
        logger.LogWarning(message, args);
    }

    public void LogWarning(Exception exception, string message, params object?[] args)
    {
        logger.LogWarning(exception, message, args);
    }

    public void LogError(string? message, params object?[] args)
    {
        logger.LogError(message, args);
    }

    public void LogError(Exception exception, string message, params object?[] args)
    {
        logger.LogError(exception, message, args);
    }
}

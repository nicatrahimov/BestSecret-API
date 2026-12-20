using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BestSecret.Logging.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretLogger(this IServiceCollection services)
    {
        services.AddScoped<IBestSecretLogger>(sp =>
        {
            var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
            var logger = loggerFactory.CreateLogger("Default");
            return new AspNetCoreLogger(logger);
        });

        return services;
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;
using BestSecret.Api.DevSeed;
using BestSecret.Api.Features.Seo;
using BestSecret.Api.Infrastructure.Errors;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using NLog;
using NLog.Extensions.Logging;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace BestSecret.Api;

internal static class ServiceRegistrator
{
    public static IServiceCollection AddInternalServices(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<BestSecretExceptionHandler>();

        services
            .AddControllers(options =>
                options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider(JsonNamingPolicy.CamelCase)))
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

        services.AddHttpContextAccessor();

        services.AddSingleton<ISitemapBuilder, SitemapBuilder>();
        services.AddSingleton<IDevCatalogMapper, DevCatalogMapper>();

        return services;
    }

    public static IServiceCollection AddScalarService(this IServiceCollection services)
    {
        services.AddOpenApi();

        return services;
    }

    public static ILogger SetupLogging()
    {
        LogManager.Setup().LoadConfigurationFromFile(Path.Combine(AppContext.BaseDirectory, "nlog.config"));

        var loggerFactory = new NLogLoggerFactory();

        return loggerFactory.CreateLogger(typeof(Program).ToString());
    }
}

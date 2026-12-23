using System.Text.Json;
using System.Text.Json.Serialization;
using BestSecret.Api.DevSeed;
using BestSecret.Api.Features.Seo;
using BestSecret.Api.Features.Import;
using BestSecret.Audiences.Implementation;
using BestSecret.Categories.Implementation;
using BestSecret.Common.Implementation;
using BestSecret.Configuration.Implementation;
using BestSecret.Logging.Implementation;
using BestSecret.Products.Implementation;
using BestSecret.Sql.Implementation;
using BestSecret.Storage.Implementation;
using BestSecret.Api.Infrastructure.Errors;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using NLog;
using NLog.Extensions.Logging;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace BestSecret.Api;

internal static class ServiceRegistrator
{
    public static IServiceCollection AddCatalogImport(this IServiceCollection services)
    {
        services.AddBestSecretLogger().AddBestSecretConfiguration(requireJwtSigningKey: false).AddBestSecretSql().AddBestSecretCommon()
            .AddBestSecretCategories().AddBestSecretAudiences().AddBestSecretProducts().AddBestSecretStorage();
        services.AddTransient<ICatalogImportCommand, CatalogImportCommand>();
        services.AddTransient<IImportFile, ImportFile>();
        services.AddTransient<IImportCatalogQuery, ImportCatalogQuery>();
        services.AddTransient<IImportProductMapper, ImportProductMapper>();
        services.AddSingleton<IImportImageAddressPolicy, ImportImageAddressPolicy>();
        services.AddHttpClient<IImportImageDownloader, ImportImageDownloader>()
            .ConfigurePrimaryHttpMessageHandler(provider => new SocketsHttpHandler
            {
                UseProxy = false,
                UseCookies = false,
                AllowAutoRedirect = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                ConnectCallback = provider.GetRequiredService<IImportImageAddressPolicy>().ConnectAsync
            });
        return services;
    }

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

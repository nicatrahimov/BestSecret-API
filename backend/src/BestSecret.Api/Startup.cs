using System.Net;
using BestSecret.Admins.Implementation;
using BestSecret.Audiences.Implementation;
using BestSecret.Categories.Implementation;
using BestSecret.Common.Implementation;
using BestSecret.Configuration;
using BestSecret.Configuration.Implementation;
using BestSecret.Api.DevSeed;
using BestSecret.Api.HostedServices;
using BestSecret.Api.Infrastructure.Auth;
using BestSecret.Logging.Implementation;
using BestSecret.Products.Implementation;
using BestSecret.Settings.Implementation;
using BestSecret.Sql.Implementation;
using BestSecret.Storage.Implementation;
using Microsoft.AspNetCore.HttpOverrides;
using Scalar.AspNetCore;

namespace BestSecret.Api;

public sealed class Startup(IHostEnvironment environment, IConfiguration configuration)
{
    public void ConfigureServices(IServiceCollection services)
    {
        if (configuration["ReverseProxy:Address"] is { Length: > 0 } address)
        {
            var proxy = IPAddress.Parse(address);
            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
                options.KnownProxies.Add(proxy);
                options.ForwardLimit = 1;
            });
        }

        // Registered first so migrations run before any other hosted service starts.
        services.AddHostedService<DatabaseMigrationHostedService>();

        services.AddHostedService<FirstAdminHostedService>();

        if (environment.IsDevelopment())
        {
            services.AddHostedService<DevCatalogSeeder>();
        }

        services
            .AddInternalServices()
            .AddBestSecretLogger()
            .AddBestSecretConfiguration()
            .AddBestSecretSql()
            .AddBestSecretCommon()
            .AddBestSecretAdmins()
            .AddBestSecretAuth()
            .AddBestSecretAudiences()
            .AddBestSecretCategories()
            .AddBestSecretProducts()
            .AddBestSecretSettings()
            .AddBestSecretStorage()
            .AddScalarService();
    }

    public void Configure(IApplicationBuilder app)
    {
        var config = app.ApplicationServices.GetRequiredService<IBestSecretConfiguration>();

        if (configuration["ReverseProxy:Address"] is { Length: > 0 })
        {
            app.UseForwardedHeaders();
        }
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        app.UseEndpoints(endpoints =>
        {
            if (config.Global.Api.DocsEnabled)
            {
                endpoints.MapOpenApi();
                endpoints.MapScalarApiReference(options => options.WithTitle("Best Secret API v1"));
            }

            endpoints.MapControllers();
        });
    }
}

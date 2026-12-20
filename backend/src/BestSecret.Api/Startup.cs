using BestSecret.Admins.Implementation;
using BestSecret.Audiences.Implementation;
using BestSecret.Categories.Implementation;
using BestSecret.Common.Implementation;
using BestSecret.Configuration;
using BestSecret.Configuration.Implementation;
using BestSecret.Api.DevSeed;
using BestSecret.Api.HostedServices;
using BestSecret.Logging.Implementation;
using BestSecret.Products.Implementation;
using BestSecret.Settings.Implementation;
using BestSecret.Sql.Implementation;
using Scalar.AspNetCore;

namespace BestSecret.Api;

public sealed class Startup(IHostEnvironment environment)
{
    public void ConfigureServices(IServiceCollection services)
    {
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
            .AddBestSecretAudiences()
            .AddBestSecretCategories()
            .AddBestSecretProducts()
            .AddBestSecretSettings()
            .AddScalarService();
    }

    public void Configure(IApplicationBuilder app)
    {
        var config = app.ApplicationServices.GetRequiredService<IBestSecretConfiguration>();

        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseRouting();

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

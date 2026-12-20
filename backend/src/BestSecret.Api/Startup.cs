using BestSecret.Configuration;
using BestSecret.Configuration.Implementation;
using BestSecret.Logging.Implementation;
using Scalar.AspNetCore;

namespace BestSecret.Api;

public sealed class Startup
{
    public void ConfigureServices(IServiceCollection services)
    {
        services
            .AddInternalServices()
            .AddBestSecretLogger()
            .AddBestSecretConfiguration()
            .AddScalarService();
    }

    public void Configure(IApplicationBuilder app)
    {
        var config = app.ApplicationServices.GetRequiredService<IBestSecretConfiguration>();

        app.UseExceptionHandler();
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

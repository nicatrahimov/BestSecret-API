using BestSecret.Configuration.Implementation.Providers;
using BestSecret.Configuration.Implementation.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Configuration.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretConfiguration(this IServiceCollection services, bool requireJwtSigningKey = true)
    {
        services.AddTransient(sp => new GlobalConfigurationService(sp.GetRequiredService<IConfiguration>(), requireJwtSigningKey));
        services.AddTransient<IBestSecretConfigurationProvider, BestSecretConfigurationProvider>();

        services.AddSingleton(sp =>
            sp.GetRequiredService<IBestSecretConfigurationProvider>().GetConfiguration());

        return services;
    }
}

using BestSecret.Configuration.Implementation.Providers;
using BestSecret.Configuration.Implementation.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Configuration.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretConfiguration(this IServiceCollection services)
    {
        services.AddTransient<GlobalConfigurationService>();
        services.AddTransient<IBestSecretConfigurationProvider, BestSecretConfigurationProvider>();

        services.AddSingleton(sp =>
            sp.GetRequiredService<IBestSecretConfigurationProvider>().GetConfiguration());

        return services;
    }
}

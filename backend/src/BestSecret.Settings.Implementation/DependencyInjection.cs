using BestSecret.Settings.Implementation.Queries;
using BestSecret.Settings.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Settings.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretSettings(this IServiceCollection services)
    {
        services.AddTransient<IGetStoreSettingsQuery, GetStoreSettingsQuery>();
        services.AddTransient<IGetActiveBannersQuery, GetActiveBannersQuery>();

        return services;
    }
}

using BestSecret.Settings.Commands;
using BestSecret.Settings.Implementation.Commands;
using BestSecret.Settings.Implementation.Queries;
using BestSecret.Settings.Implementation.Validators;
using BestSecret.Settings.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Settings.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretSettings(this IServiceCollection services)
    {
        services.AddTransient<IGetStoreSettingsQuery, GetStoreSettingsQuery>();
        services.AddTransient<IGetActiveBannersQuery, GetActiveBannersQuery>();
        services.AddTransient<IUpdateStoreSettingsCommand, UpdateStoreSettingsCommand>();
        services.AddTransient<IStoreSettingsValidator, StoreSettingsValidator>();

        services.AddTransient<IGetAdminBannerQuery, GetAdminBannerQuery>();
        services.AddTransient<IGetAdminBannersQuery, GetAdminBannersQuery>();
        services.AddTransient<ISaveBannerCommand, SaveBannerCommand>();
        services.AddTransient<IDeleteBannerCommand, DeleteBannerCommand>();
        services.AddTransient<ISetBannerImageCommand, SetBannerImageCommand>();
        services.AddTransient<IBannerValidator, BannerValidator>();
        return services;
    }
}

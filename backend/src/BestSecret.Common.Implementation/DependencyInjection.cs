using BestSecret.Common.Implementation.Pricing;
using BestSecret.Common.Implementation.Text;
using BestSecret.Common.Pricing;
using BestSecret.Common.Text;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Common.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretCommon(this IServiceCollection services)
    {
        services.AddSingleton<ISearchTextBuilder, SearchTextBuilder>();
        services.AddSingleton<ISlugGenerator, SlugGenerator>();
        services.AddSingleton<IPriceCalculator, PriceCalculator>();

        return services;
    }
}

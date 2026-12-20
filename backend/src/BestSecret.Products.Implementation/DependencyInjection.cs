using BestSecret.Products.Commands;
using BestSecret.Products.Implementation.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Products.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretProducts(this IServiceCollection services)
    {
        services.AddTransient<ISaveProductCommand, SaveProductCommand>();

        return services;
    }
}

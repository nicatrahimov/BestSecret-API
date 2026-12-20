using BestSecret.Products.Commands;
using BestSecret.Products.Implementation.Commands;
using BestSecret.Products.Implementation.Queries;
using BestSecret.Products.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Products.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretProducts(this IServiceCollection services)
    {
        services.AddTransient<ISaveProductCommand, SaveProductCommand>();
        services.AddTransient<IGetCatalogPageQuery, GetCatalogPageQuery>();
        services.AddTransient<IGetProductBySlugQuery, GetProductBySlugQuery>();
        services.AddTransient<IValidateCartQuery, ValidateCartQuery>();
        services.AddTransient<IGetActiveProductSlugsQuery, GetActiveProductSlugsQuery>();

        return services;
    }
}

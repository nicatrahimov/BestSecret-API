using BestSecret.Categories.Commands;
using BestSecret.Categories.Implementation.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Categories.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretCategories(this IServiceCollection services)
    {
        services.AddTransient<ICreateCategoryCommand, CreateCategoryCommand>();

        return services;
    }
}

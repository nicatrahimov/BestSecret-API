using BestSecret.Categories.Commands;
using BestSecret.Categories.Implementation.Commands;
using BestSecret.Categories.Implementation.Queries;
using BestSecret.Categories.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Categories.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretCategories(this IServiceCollection services)
    {
        services.AddTransient<ICreateCategoryCommand, CreateCategoryCommand>();
        services.AddTransient<IGetActiveCategoryTreeQuery, GetActiveCategoryTreeQuery>();

        return services;
    }
}

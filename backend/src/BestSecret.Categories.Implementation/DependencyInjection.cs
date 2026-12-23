using BestSecret.Categories.Commands;
using BestSecret.Categories.Implementation.Builders;
using BestSecret.Categories.Implementation.Commands;
using BestSecret.Categories.Implementation.Queries;
using BestSecret.Categories.Implementation.Validators;
using BestSecret.Categories.Models;
using BestSecret.Categories.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Categories.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretCategories(this IServiceCollection services)
    {
        services.AddTransient<ICreateCategoryCommand, CreateCategoryCommand>();
        services.AddTransient<IUpdateCategoryCommand, UpdateCategoryCommand>();
        services.AddTransient<IDeleteCategoryCommand, DeleteCategoryCommand>();
        services.AddTransient<IReorderCategoriesCommand, ReorderCategoriesCommand>();
        services.AddTransient<ISetCategoryImageCommand, SetCategoryImageCommand>();
        services.AddTransient<IGetActiveCategoryTreeQuery, GetActiveCategoryTreeQuery>();
        services.AddTransient<IGetAdminCategoryTreeQuery, GetAdminCategoryTreeQuery>();
        services.AddTransient<IGetAdminCategoryQuery, GetAdminCategoryQuery>();
        services.AddSingleton<ICreateCategoryValidator, CreateCategoryValidator>();
        services.AddSingleton<IUpdateCategoryValidator, UpdateCategoryValidator>();
        services.AddSingleton<ITreeAssembler, TreeAssembler>();
        services.AddSingleton<ICategoryTreeBuilder, CategoryTreeBuilder>();
        services.AddSingleton<IAdminCategoryTreeBuilder, AdminCategoryTreeBuilder>();

        return services;
    }
}

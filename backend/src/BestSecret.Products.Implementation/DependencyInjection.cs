using BestSecret.Products.Commands;
using BestSecret.Products.Implementation.Builders;
using BestSecret.Products.Implementation.Calculators;
using BestSecret.Products.Implementation.Commands;
using BestSecret.Products.Implementation.Composers;
using BestSecret.Products.Implementation.Mappers;
using BestSecret.Products.Implementation.Queries;
using BestSecret.Products.Implementation.Validators;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Products.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretProducts(this IServiceCollection services)
    {
        services.AddTransient<ISaveProductCommand, SaveProductCommand>();
        services.AddTransient<ISetProductFlagsCommand, SetProductFlagsCommand>();
        services.AddTransient<IDeleteProductCommand, DeleteProductCommand>();
        services.AddTransient<IAddProductImagesCommand, AddProductImagesCommand>();
        services.AddTransient<IReorderProductImagesCommand, ReorderProductImagesCommand>();
        services.AddTransient<IDeleteProductImageCommand, DeleteProductImageCommand>();
        services.AddTransient<IRebuildProductSearchTextCommand, RebuildProductSearchTextCommand>();
        services.AddTransient<IRebuildProductsSearchTextCommand, RebuildProductsSearchTextCommand>();
        services.AddTransient<IGetCatalogPageQuery, GetCatalogPageQuery>();
        services.AddTransient<IGetProductBySlugQuery, GetProductBySlugQuery>();
        services.AddTransient<IValidateCartQuery, ValidateCartQuery>();
        services.AddTransient<IGetActiveProductSlugsQuery, GetActiveProductSlugsQuery>();
        services.AddTransient<IGetAdminProductPageQuery, GetAdminProductPageQuery>();
        services.AddTransient<IGetAdminProductQuery, GetAdminProductQuery>();
        services.AddTransient<IGetDashboardQuery, GetDashboardQuery>();
        services.AddSingleton<ICatalogSqlBuilder, CatalogSqlBuilder>();
        services.AddSingleton<IAdminProductSqlBuilder, AdminProductSqlBuilder>();
        services.AddSingleton<ILikePatternEscaper, LikePatternEscaper>();
        services.AddSingleton<IAdminProductMapper, AdminProductMapper>();
        services.AddSingleton<ISaveProductValidator, SaveProductValidator>();
        services.AddSingleton<IActiveProductRules, ActiveProductRules>();
        services.AddSingleton<IProductSearchTextComposer, ProductSearchTextComposer>();
        services.AddSingleton<ICatalogItemMapper, CatalogItemMapper>();
        services.AddSingleton<IProductDetailMapper, ProductDetailMapper>();
        services.AddSingleton<ICartLineMapper, CartLineMapper>();
        services.AddSingleton<ICartCalculator, CartCalculator>();

        return services;
    }
}

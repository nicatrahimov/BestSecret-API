using System.Collections.Immutable;

namespace BestSecret.Products.Models;

public sealed record DashboardModel(
    int Products,
    int ActiveProducts,
    int DiscountedProducts,
    int FeaturedProducts,
    int OutOfStockProducts,
    int Categories,
    ImmutableList<CategoryProductCountModel> ProductsPerCategory);

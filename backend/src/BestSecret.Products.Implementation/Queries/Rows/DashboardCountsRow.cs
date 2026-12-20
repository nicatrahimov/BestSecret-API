namespace BestSecret.Products.Implementation.Queries.Rows;

internal sealed record DashboardCountsRow(
    int Products,
    int ActiveProducts,
    int DiscountedProducts,
    int FeaturedProducts,
    int OutOfStockProducts,
    int Categories);

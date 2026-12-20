using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Products.Implementation.Queries;

internal sealed class GetDashboardQuery(
    IBestSecretSingleOrDefaultQuery<DashboardCountsRow> countsQuery,
    IBestSecretQuery<CategoryProductCountModel> perCategoryQuery) : IGetDashboardQuery
{
    private const string CountsSql = """
        SELECT (SELECT COUNT(*) FROM products)::int AS "Products",
               (SELECT COUNT(*) FROM products WHERE is_active)::int AS "ActiveProducts",
               (SELECT COUNT(*) FROM products p
                WHERE EXISTS (SELECT 1 FROM product_variants v WHERE v.product_id = p.id AND v.sale_price IS NOT NULL))::int AS "DiscountedProducts",
               (SELECT COUNT(*) FROM products WHERE is_featured)::int AS "FeaturedProducts",
               (SELECT COUNT(*) FROM products p
                WHERE NOT EXISTS (SELECT 1 FROM product_variants v WHERE v.product_id = p.id AND v.in_stock))::int AS "OutOfStockProducts",
               (SELECT COUNT(*) FROM categories)::int AS "Categories"
        """;

    private const string PerCategorySql = """
        SELECT c.id AS "Id",
               c.name_az AS "NameAz",
               c.name_en AS "NameEn",
               (SELECT COUNT(DISTINCT pc.product_id)
                FROM product_categories pc
                JOIN categories k ON k.id = pc.category_id
                WHERE k.id = c.id OR k.parent_id = c.id)::int AS "ProductCount"
        FROM categories c
        WHERE c.parent_id IS NULL
        ORDER BY c.sort_order, c.id
        """;

    public async Task<DashboardModel> QueryAsync()
    {
        var counts = await countsQuery.QueryAsync(CountsSql) ?? throw new InvalidOperationException("The dashboard counts query returned no row.");
        var perCategory = await perCategoryQuery.QueryAsync(PerCategorySql);

        return new DashboardModel(
            counts.Products, counts.ActiveProducts, counts.DiscountedProducts, counts.FeaturedProducts,
            counts.OutOfStockProducts, counts.Categories, perCategory);
    }
}

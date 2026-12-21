using BestSecret.Products.Implementation.Builders;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Products.Implementation.Queries;

internal sealed class GetAdminProductPageQuery(
    IBestSecretSingleOrDefaultQuery<int> countQuery,
    IBestSecretQuery<AdminProductListItemModel> itemsQuery,
    IAdminProductSqlBuilder sqlBuilder) : IGetAdminProductPageQuery
{
    private const int MaxPageSize = 100;

    private const string FromSql = """
        FROM products p
        CROSS JOIN LATERAL (
            SELECT COALESCE(bool_or(v.in_stock), false) AS in_stock,
                   COUNT(*) AS variant_count
            FROM product_variants v
            WHERE v.product_id = p.id) s
        LEFT JOIN LATERAL (
            SELECT v.price, v.sale_price
            FROM product_variants v
            WHERE v.product_id = p.id AND v.is_default
            LIMIT 1) d ON true
        WHERE true
        """;

    public async Task<AdminProductPageModel> QueryAsync(AdminProductFilterModel filter)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, MaxPageSize);
        var (where, parameters) = sqlBuilder.BuildWhere(filter);

        var total = await countQuery.QueryAsync($"SELECT COUNT(*)::int {FromSql}{where}", parameters);

        parameters["limit"] = pageSize;
        parameters["offset"] = (long)(page - 1) * pageSize;
        var itemsSql = $"""
            SELECT p.id AS "Id",
                   p.brand AS "Brand",
                   p.name_az AS "NameAz",
                   p.name_en AS "NameEn",
                   p.slug_az AS "SlugAz",
                   p.slug_en AS "SlugEn",
                   (SELECT i.file_key FROM product_images i WHERE i.product_id = p.id ORDER BY i.sort_order, i.id LIMIT 1) AS "ImageKey",
                   p.is_active AS "IsActive",
                   p.is_featured AS "IsFeatured",
                   p.is_best_seller AS "IsBestSeller",
                   p.is_new AS "IsNew",
                   s.variant_count::int AS "VariantCount",
                   COALESCE(d.price, 0) AS "Price",
                   d.sale_price AS "SalePrice",
                   s.in_stock AS "InStock",
                   ({sqlBuilder.NeedsAttentionExpression}) AS "NeedsAttention",
                   p.updated_at AS "UpdatedAt"
            {FromSql}{where}
            ORDER BY p.updated_at DESC, p.id
            LIMIT @limit OFFSET @offset
            """;
        var items = await itemsQuery.QueryAsync(itemsSql, parameters);

        return new AdminProductPageModel(items, page, pageSize, total);
    }
}

using System.Collections.Immutable;
using BestSecret.Products.Implementation.Builders;
using BestSecret.Products.Implementation.Mappers;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Products.Implementation.Queries;

internal sealed class GetCatalogPageQuery(
    IBestSecretSingleOrDefaultQuery<int> countQuery,
    IBestSecretQuery<CatalogItemRow> itemsQuery,
    IBestSecretQuery<CatalogVariantRow> variantsQuery,
    ICatalogItemMapper itemMapper,
    ICatalogSqlBuilder sqlBuilder) : IGetCatalogPageQuery
{
    // Per-product aggregates and the default variant's effective price, shared by count and page queries.
    private const string FromSql = """
        FROM products p
        CROSS JOIN LATERAL (
            SELECT COALESCE(bool_or(v.in_stock), false) AS in_stock,
                   COUNT(*) AS variant_count,
                   COALESCE(MAX(CASE WHEN v.sale_price IS NOT NULL AND v.sale_price < v.price
                                     THEN ROUND((1 - v.sale_price / v.price) * 100) ELSE 0 END), 0) AS max_discount
            FROM product_variants v
            WHERE v.product_id = p.id) s
        LEFT JOIN LATERAL (
            SELECT COALESCE(v.sale_price, v.price) AS effective_price
            FROM product_variants v
            WHERE v.product_id = p.id AND v.is_default
            LIMIT 1) d ON true
        WHERE p.is_active AND s.variant_count > 0
        """;

    private const string PageSql = """
        SELECT p.id AS "Id",
               p.slug_az AS "SlugAz",
               p.slug_en AS "SlugEn",
               p.brand AS "Brand",
               p.name_az AS "NameAz",
               p.name_en AS "NameEn",
               (SELECT i.file_key FROM product_images i WHERE i.product_id = p.id ORDER BY i.sort_order, i.id LIMIT 1) AS "ImageKey",
               p.is_featured AS "IsFeatured",
               p.is_best_seller AS "IsBestSeller",
               p.is_new AS "IsNew",
               s.in_stock AS "InStock",
               s.variant_count::int AS "VariantCount"
        """;

    private const string VariantsSql = """
        SELECT v.product_id AS "ProductId",
               v.id AS "Id",
               v.volume AS "Volume",
               v.color_az AS "ColorAz",
               v.color_en AS "ColorEn",
               v.color_code AS "ColorCode",
               v.color_hex AS "ColorHex",
               v.price AS "Price",
               v.sale_price AS "SalePrice",
               v.in_stock AS "InStock",
               v.is_default AS "IsDefault"
        FROM product_variants v
        WHERE v.product_id = ANY(@ids)
        ORDER BY v.sort_order, v.id
        """;

    public async Task<CatalogPageModel> QueryAsync(CatalogFilterModel filter)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 60);
        var (where, parameters) = sqlBuilder.BuildWhere(filter);

        var total = await countQuery.QueryAsync($"SELECT COUNT(*)::int {FromSql}{where}", parameters);

        parameters["limit"] = pageSize;
        parameters["offset"] = (long)(page - 1) * pageSize;
        var itemsSql = $"{PageSql} {FromSql}{where} ORDER BY {sqlBuilder.OrderBy(filter)}, p.id LIMIT @limit OFFSET @offset";
        var rows = await itemsQuery.QueryAsync(itemsSql, parameters);

        if (rows.Count == 0)
        {
            return new CatalogPageModel([], page, pageSize, total);
        }

        var variantRows = await variantsQuery.QueryAsync(VariantsSql, new { ids = rows.Select(r => r.Id).ToArray() });
        var variantsByProduct = variantRows.ToLookup(v => v.ProductId);

        var items = rows
            .Select(r => itemMapper.ToItem(r, variantsByProduct[r.Id].ToImmutableList()))
            .OfType<CatalogItemModel>()
            .ToImmutableList();

        return new CatalogPageModel(items, page, pageSize, total);
    }
}

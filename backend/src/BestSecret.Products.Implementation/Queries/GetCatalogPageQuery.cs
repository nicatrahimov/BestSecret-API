using System.Collections.Immutable;
using BestSecret.Common.Pricing;
using BestSecret.Common.Text;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Products.Implementation.Queries;

internal sealed class GetCatalogPageQuery(
    IBestSecretSingleOrDefaultQuery<int> countQuery,
    IBestSecretQuery<GetCatalogPageQuery.ItemRow> itemsQuery,
    IBestSecretQuery<GetCatalogPageQuery.VariantRow> variantsQuery) : IGetCatalogPageQuery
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

    private const string AudienceFilter = """
         AND EXISTS (SELECT 1 FROM product_audiences pa
                     JOIN audiences a ON a.id = pa.audience_id
                     WHERE pa.product_id = p.id
                       AND (a.code = @audience OR a.slug_az = @audience OR a.slug_en = @audience))
        """;

    private const string CategoryFilter = """
         AND EXISTS (SELECT 1 FROM product_categories pc
                     JOIN categories c ON c.id = pc.category_id
                     WHERE pc.product_id = p.id
                       AND c.is_active
                       AND (c.parent_id IS NULL OR EXISTS (SELECT 1 FROM categories pp WHERE pp.id = c.parent_id AND pp.is_active))
                       AND EXISTS (SELECT 1 FROM categories r
                                   WHERE r.is_active
                                     AND (r.slug_az = @category OR r.slug_en = @category)
                                     AND (r.id = c.id OR r.id = c.parent_id)))
        """;

    private const string OnSaleFilter = " AND s.max_discount > 0";
    private const string FeaturedFilter = " AND p.is_featured";
    private const string BestSellerFilter = " AND p.is_best_seller";
    private const string IsNewFilter = " AND p.is_new";

    private const string RecommendedOrder =
        "s.in_stock DESC, p.is_featured DESC, p.is_best_seller DESC, p.is_new DESC, p.sort_order, lower(p.brand), p.name_az";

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

    internal sealed record ItemRow(
        Guid Id,
        string SlugAz,
        string SlugEn,
        string Brand,
        string NameAz,
        string NameEn,
        string? ImageKey,
        bool IsFeatured,
        bool IsBestSeller,
        bool IsNew,
        bool InStock,
        int VariantCount);

    internal sealed record VariantRow(
        Guid ProductId,
        Guid Id,
        string? Volume,
        string? ColorAz,
        string? ColorEn,
        string? ColorCode,
        string? ColorHex,
        decimal Price,
        decimal? SalePrice,
        bool InStock,
        bool IsDefault);

    public async Task<CatalogPageModel> QueryAsync(CatalogFilterModel filter)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 60);
        var (where, parameters) = BuildWhere(filter);

        var total = await countQuery.QueryAsync($"SELECT COUNT(*)::int {FromSql}{where}", parameters);

        parameters["limit"] = pageSize;
        parameters["offset"] = (long)(page - 1) * pageSize;
        var itemsSql = $"{PageSql} {FromSql}{where} ORDER BY {OrderBy(filter)}, p.id LIMIT @limit OFFSET @offset";
        var rows = await itemsQuery.QueryAsync(itemsSql, parameters);

        if (rows.Count == 0)
        {
            return new CatalogPageModel([], page, pageSize, total);
        }

        var variantRows = await variantsQuery.QueryAsync(VariantsSql, new { ids = rows.Select(r => r.Id).ToArray() });
        var variantsByProduct = variantRows.ToLookup(v => v.ProductId);

        var items = rows
            .Select(r => ToItem(r, variantsByProduct[r.Id].ToList()))
            .OfType<CatalogItemModel>()
            .ToImmutableList();

        return new CatalogPageModel(items, page, pageSize, total);
    }

    private static (string Where, Dictionary<string, object?> Parameters) BuildWhere(CatalogFilterModel filter)
    {
        var where = new System.Text.StringBuilder();
        var parameters = new Dictionary<string, object?>();

        if (!string.IsNullOrWhiteSpace(filter.Audience))
        {
            where.Append(AudienceFilter);
            parameters["audience"] = filter.Audience.Trim().ToLowerInvariant();
        }

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            where.Append(CategoryFilter);
            parameters["category"] = filter.Category.Trim().ToLowerInvariant();
        }

        var tokens = SearchText.Tokens(filter.Query).Take(10).ToList();
        for (var i = 0; i < tokens.Count; i++)
        {
            // The parameter name is generated from the index; the token itself only ever travels as a value.
            where.Append(" AND p.search_text LIKE '%' || @t").Append(i).Append(" || '%'");
            parameters[$"t{i}"] = EscapeLike(tokens[i]);
        }

        if (filter.OnSale) where.Append(OnSaleFilter);
        if (filter.Featured) where.Append(FeaturedFilter);
        if (filter.BestSeller) where.Append(BestSellerFilter);
        if (filter.IsNew) where.Append(IsNewFilter);

        return (where.ToString(), parameters);
    }

    private static string EscapeLike(string token) =>
        token.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static string OrderBy(CatalogFilterModel filter)
    {
        var name = filter.Lang == "en" ? "p.name_en" : "p.name_az";

        return filter.Sort switch
        {
            CatalogSort.PriceAsc => $"d.effective_price ASC NULLS LAST, {name}",
            CatalogSort.PriceDesc => $"d.effective_price DESC NULLS LAST, {name}",
            CatalogSort.Name => $"lower(p.brand), {name}",
            CatalogSort.Discount => $"s.max_discount DESC, {RecommendedOrder}",
            _ => RecommendedOrder
        };
    }

    private static CatalogItemModel? ToItem(ItemRow row, List<VariantRow> variants)
    {
        var chosen = variants.FirstOrDefault(v => v.IsDefault) ?? variants.FirstOrDefault();
        if (chosen is null)
        {
            return null;
        }

        var defaultVariant = new ProductVariantModel(
            chosen.Id, chosen.Volume, chosen.ColorAz, chosen.ColorEn, chosen.ColorCode, chosen.ColorHex,
            chosen.Price, chosen.SalePrice, Price.DiscountPercent(chosen.Price, chosen.SalePrice),
            chosen.InStock, chosen.IsDefault);
        var maxDiscount = variants.Max(v => Price.DiscountPercent(v.Price, v.SalePrice));

        return new CatalogItemModel(
            row.Id, row.SlugAz, row.SlugEn, row.Brand, row.NameAz, row.NameEn, row.ImageKey,
            row.IsFeatured, row.IsBestSeller, row.IsNew, row.InStock, row.VariantCount, maxDiscount, defaultVariant);
    }
}

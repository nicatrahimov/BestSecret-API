using System.Text;
using BestSecret.Common.Text;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Builders;

internal sealed class CatalogSqlBuilder(ISearchTextBuilder searchTextBuilder) : ICatalogSqlBuilder
{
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

    public (string Where, Dictionary<string, object?> Parameters) BuildWhere(CatalogFilterModel filter)
    {
        var where = new StringBuilder();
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

        var tokens = searchTextBuilder.Tokens(filter.Query).Take(10).ToList();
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

    public string OrderBy(CatalogFilterModel filter)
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

    private string EscapeLike(string token) =>
        token.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}

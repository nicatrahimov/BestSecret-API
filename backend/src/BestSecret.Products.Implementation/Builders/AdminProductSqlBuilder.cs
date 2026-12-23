using System.Text;
using BestSecret.Common.Text;
using BestSecret.Products.Models;

namespace BestSecret.Products.Implementation.Builders;

internal sealed class AdminProductSqlBuilder(ISearchTextBuilder searchTextBuilder, ILikePatternEscaper likePatternEscaper)
    : IAdminProductSqlBuilder
{
    private const string CategoryFilter = """
         AND EXISTS (SELECT 1 FROM product_categories pc JOIN categories c ON c.id = pc.category_id
                     WHERE pc.product_id = p.id AND (c.id = @categoryId OR c.parent_id = @categoryId))
        """;

    private const string AudienceFilter = """
         AND EXISTS (SELECT 1 FROM product_audiences pa JOIN audiences a ON a.id = pa.audience_id
                     WHERE pa.product_id = p.id AND a.code = @audience)
        """;

    public string NeedsAttentionExpression { get; } = """
        NOT p.is_active AND (p.name_az = '' OR p.name_en = ''
            OR NOT EXISTS (SELECT 1 FROM product_categories pc WHERE pc.product_id = p.id)
            OR NOT EXISTS (SELECT 1 FROM product_audiences pa WHERE pa.product_id = p.id)
            OR NOT EXISTS (SELECT 1 FROM product_variants v WHERE v.product_id = p.id AND v.is_default))
        """;

    public (string Where, Dictionary<string, object?> Parameters) BuildWhere(AdminProductFilterModel filter)
    {
        var where = new StringBuilder();
        var parameters = new Dictionary<string, object?>();

        switch (filter.Status)
        {
            case AdminProductStatus.Active:
                where.Append(" AND p.is_active");
                break;
            case AdminProductStatus.Inactive:
                where.Append(" AND NOT p.is_active");
                break;
            case AdminProductStatus.NeedsAttention:
                where.Append(" AND ").Append(NeedsAttentionExpression);
                break;
        }

        if (filter.CategoryId is { } categoryId)
        {
            where.Append(CategoryFilter);
            parameters["categoryId"] = categoryId;
        }

        if (!string.IsNullOrWhiteSpace(filter.AudienceCode))
        {
            where.Append(AudienceFilter);
            parameters["audience"] = filter.AudienceCode.Trim().ToLowerInvariant();
        }

        var tokens = searchTextBuilder.Tokens(filter.Query).Take(10).ToList();
        for (var i = 0; i < tokens.Count; i++)
        {
            // The parameter name is generated from the index; the token itself only ever travels as a value.
            where.Append(" AND p.search_text LIKE '%' || @t").Append(i).Append(" || '%'");
            parameters[$"t{i}"] = likePatternEscaper.Escape(tokens[i]);
        }

        return (where.ToString(), parameters);
    }
}

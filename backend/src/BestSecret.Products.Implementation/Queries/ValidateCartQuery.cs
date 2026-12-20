using System.Collections.Immutable;
using BestSecret.Products.Implementation.Calculators;
using BestSecret.Products.Implementation.Mappers;
using BestSecret.Products.Implementation.Queries.Rows;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Products.Implementation.Queries;

internal sealed class ValidateCartQuery(
    IBestSecretQuery<CartVariantRow> variantsQuery,
    ICartCalculator calculator,
    ICartLineMapper mapper) : IValidateCartQuery
{
    private const string VariantsSql = """
        SELECT v.id AS "VariantId",
               p.id AS "ProductId",
               p.slug_az AS "SlugAz",
               p.slug_en AS "SlugEn",
               p.brand AS "Brand",
               p.name_az AS "NameAz",
               p.name_en AS "NameEn",
               (SELECT i.file_key
                FROM product_images i
                WHERE i.product_id = p.id
                ORDER BY i.sort_order, i.id
                LIMIT 1) AS "ImageKey",
               v.volume AS "Volume",
               v.color_az AS "ColorAz",
               v.color_en AS "ColorEn",
               v.color_code AS "ColorCode",
               v.price AS "Price",
               v.sale_price AS "SalePrice",
               v.in_stock AS "InStock"
        FROM product_variants v
        JOIN products p ON p.id = v.product_id
        WHERE v.id = ANY(@ids) AND p.is_active
        """;


    public async Task<CartValidationModel> QueryAsync(ImmutableList<CartLineModel> lines)
    {
        var merged = calculator.Merge(lines);

        var rows = (await variantsQuery.QueryAsync(VariantsSql, new { ids = merged.Select(l => l.VariantId).ToArray() }))
            .ToDictionary(r => r.VariantId);

        var results = merged.Select(line => rows.TryGetValue(line.VariantId, out var row)
            ? mapper.ToResult(line, row)
            : mapper.NotFound(line)).ToImmutableList();

        return calculator.Summarize(results);
    }
}

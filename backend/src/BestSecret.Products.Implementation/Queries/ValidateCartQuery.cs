using System.Collections.Immutable;
using BestSecret.Common.Pricing;
using BestSecret.Products.Models;
using BestSecret.Products.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Products.Implementation.Queries;

internal sealed class ValidateCartQuery(
    IBestSecretQuery<ValidateCartQuery.VariantRow> variantsQuery) : IValidateCartQuery
{
    private const int MaxQuantity = 99;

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

    internal sealed record VariantRow(
        Guid VariantId,
        Guid ProductId,
        string SlugAz,
        string SlugEn,
        string Brand,
        string NameAz,
        string NameEn,
        string? ImageKey,
        string? Volume,
        string? ColorAz,
        string? ColorEn,
        string? ColorCode,
        decimal Price,
        decimal? SalePrice,
        bool InStock);

    public async Task<CartValidationModel> QueryAsync(ImmutableList<CartLineModel> lines)
    {
        var merged = lines
            .GroupBy(l => l.VariantId)
            .Select(g => new CartLineModel(g.Key, Math.Min(MaxQuantity, g.Sum(l => l.Quantity))))
            .ToList();

        var rows = (await variantsQuery.QueryAsync(VariantsSql, new { ids = merged.Select(l => l.VariantId).ToArray() }))
            .ToDictionary(r => r.VariantId);

        var results = merged.Select(line => rows.TryGetValue(line.VariantId, out var row)
            ? ToResult(line, row)
            : NotFound(line)).ToImmutableList();

        var counted = results.Where(r => r.Status == CartLineStatus.Ok).ToList();
        var subtotal = counted.Sum(r => r.Price!.Value * r.Quantity);
        var total = counted.Sum(r => Price.Effective(r.Price!.Value, r.SalePrice) * r.Quantity);

        return new CartValidationModel(results, subtotal, total, subtotal - total);
    }

    private static CartLineResultModel ToResult(CartLineModel line, VariantRow row)
    {
        var status = row.InStock ? CartLineStatus.Ok : CartLineStatus.OutOfStock;
        var lineTotal = row.InStock ? Price.Effective(row.Price, row.SalePrice) * line.Quantity : 0m;

        return new CartLineResultModel(
            line.VariantId, line.Quantity, status, row.ProductId, row.SlugAz, row.SlugEn, row.Brand, row.NameAz,
            row.NameEn, row.ImageKey, row.Volume, row.ColorAz, row.ColorEn, row.ColorCode, row.Price, row.SalePrice,
            Price.DiscountPercent(row.Price, row.SalePrice), lineTotal);
    }

    private static CartLineResultModel NotFound(CartLineModel line) =>
        new(line.VariantId, line.Quantity, CartLineStatus.NotFound, null, null, null, null, null, null, null, null,
            null, null, null, null, null, 0, 0m);
}

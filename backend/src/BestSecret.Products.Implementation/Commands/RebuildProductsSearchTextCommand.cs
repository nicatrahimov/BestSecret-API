using System.Collections.Immutable;
using BestSecret.Products.Commands;
using BestSecret.Products.Implementation.Commands.Rows;
using BestSecret.Products.Implementation.Composers;
using BestSecret.Sql.Transactions;

namespace BestSecret.Products.Implementation.Commands;

internal sealed class RebuildProductsSearchTextCommand(
    IBestSecretTransactionFactory transactionFactory,
    IProductSearchTextComposer searchTextComposer) : IRebuildProductsSearchTextCommand
{
    private const string ProductsSql = """
        SELECT p.id AS "Id", p.brand AS "Brand", p.name_az AS "NameAz", p.name_en AS "NameEn"
        FROM products p
        WHERE p.id = ANY(@ids)
        """;

    private const string CategoriesSql = """
        SELECT pc.product_id AS "ProductId", c.name_az AS "NameAz", c.name_en AS "NameEn",
               parent.name_az AS "ParentNameAz", parent.name_en AS "ParentNameEn"
        FROM product_categories pc
        JOIN categories c ON c.id = pc.category_id
        LEFT JOIN categories parent ON parent.id = c.parent_id
        WHERE pc.product_id = ANY(@ids)
        """;

    private const string VariantsSql = """
        SELECT v.product_id AS "ProductId", v.volume AS "Volume", v.color_az AS "ColorAz",
               v.color_en AS "ColorEn", v.color_code AS "ColorCode"
        FROM product_variants v
        WHERE v.product_id = ANY(@ids)
        ORDER BY v.sort_order
        """;

    private const string UpdateSql = "UPDATE products SET search_text = @searchText WHERE id = @id";

    public async Task<int> ExecuteAsync(ImmutableList<Guid> productIds)
    {
        ArgumentNullException.ThrowIfNull(productIds);

        if (productIds.IsEmpty)
        {
            return 0;
        }

        var ids = productIds.ToArray();
        await using var transaction = await transactionFactory.BeginAsync();
        await transaction.LockCatalogAsync();

        var products = await transaction.QueryAsync<SearchProductRow>(ProductsSql, new { ids });
        var categories = (await transaction.QueryAsync<SearchCategoryRow>(CategoriesSql, new { ids }))
            .ToLookup(c => c.ProductId);
        var variants = (await transaction.QueryAsync<SearchVariantRow>(VariantsSql, new { ids }))
            .ToLookup(v => v.ProductId);

        foreach (var product in products)
        {
            var searchText = searchTextComposer.Compose(new ProductSearchTextParts(
                product.Brand,
                product.NameAz,
                product.NameEn,
                [.. variants[product.Id].Select(v => new SearchVariantPart(v.Volume, v.ColorAz, v.ColorEn, v.ColorCode))],
                [.. categories[product.Id].Select(c => new SearchCategoryPart(c.NameAz, c.NameEn, c.ParentNameAz, c.ParentNameEn))]));
            await transaction.ExecuteAsync(UpdateSql, new { id = product.Id, searchText });
        }

        await transaction.CommitAsync();

        return products.Count;
    }
}

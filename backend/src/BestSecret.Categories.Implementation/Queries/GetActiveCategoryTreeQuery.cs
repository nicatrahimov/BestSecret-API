using System.Collections.Immutable;
using BestSecret.Categories.Implementation.Builders;
using BestSecret.Categories.Implementation.Queries.Rows;
using BestSecret.Categories.Models;
using BestSecret.Categories.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Categories.Implementation.Queries;

internal sealed class GetActiveCategoryTreeQuery(
    IBestSecretQuery<CategoryRow> query,
    ICategoryTreeBuilder treeBuilder) : IGetActiveCategoryTreeQuery
{
    // Ordering matters: siblings keep sort_order, name_en order when the tree is built.
    // Distinct active products linked to the category or to one of its direct children.
    private const string Sql = """
        SELECT c.id AS "Id",
               c.parent_id AS "ParentId",
               c.name_az AS "NameAz",
               c.name_en AS "NameEn",
               c.slug_az AS "SlugAz",
               c.slug_en AS "SlugEn",
               c.image_key AS "ImageKey",
               (SELECT COUNT(DISTINCT pc.product_id)
                FROM product_categories pc
                JOIN products p ON p.id = pc.product_id
                WHERE p.is_active
                  AND (pc.category_id = c.id
                       OR pc.category_id IN (SELECT ch.id FROM categories ch WHERE ch.parent_id = c.id AND ch.is_active)))::int AS "ProductCount"
        FROM categories c
        WHERE c.is_active
        ORDER BY c.sort_order, c.name_en
        """;


    public async Task<ImmutableList<CategoryNodeModel>> QueryAsync()
    {
        var rows = await query.QueryAsync(Sql);

        return treeBuilder.Build(rows);
    }
}

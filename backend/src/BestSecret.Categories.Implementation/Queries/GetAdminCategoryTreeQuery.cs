using System.Collections.Immutable;
using BestSecret.Categories.Implementation.Builders;
using BestSecret.Categories.Implementation.Queries.Rows;
using BestSecret.Categories.Models;
using BestSecret.Categories.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Categories.Implementation.Queries;

internal sealed class GetAdminCategoryTreeQuery(
    IBestSecretQuery<AdminCategoryRow> query,
    IAdminCategoryTreeBuilder treeBuilder) : IGetAdminCategoryTreeQuery
{
    // Distinct products of any state linked to the category or to one of its direct children.
    private const string Sql = """
        SELECT c.id AS "Id",
               c.parent_id AS "ParentId",
               c.name_az AS "NameAz",
               c.name_en AS "NameEn",
               c.slug_az AS "SlugAz",
               c.slug_en AS "SlugEn",
               c.image_key AS "ImageKey",
               c.is_active AS "IsActive",
               c.sort_order AS "SortOrder",
               (SELECT COUNT(DISTINCT pc.product_id)
                FROM product_categories pc
                WHERE pc.category_id = c.id
                   OR pc.category_id IN (SELECT ch.id FROM categories ch WHERE ch.parent_id = c.id))::int AS "ProductCount"
        FROM categories c
        ORDER BY c.sort_order, c.id
        """;

    public async Task<ImmutableList<AdminCategoryNodeModel>> QueryAsync()
    {
        var rows = await query.QueryAsync(Sql);

        return treeBuilder.Build(rows);
    }
}

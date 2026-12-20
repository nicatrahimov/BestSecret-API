using System.Collections.Immutable;
using BestSecret.Categories.Models;
using BestSecret.Categories.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Categories.Implementation.Queries;

internal sealed class GetActiveCategoryTreeQuery(IBestSecretQuery<GetActiveCategoryTreeQuery.Row> query) : IGetActiveCategoryTreeQuery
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

    internal sealed record Row(
        Guid Id,
        Guid? ParentId,
        string NameAz,
        string NameEn,
        string SlugAz,
        string SlugEn,
        string? ImageKey,
        int ProductCount);

    public async Task<ImmutableList<CategoryNodeModel>> QueryAsync()
    {
        var rows = await query.QueryAsync(Sql);
        var byParent = rows.ToLookup(r => r.ParentId);

        // Roots are rows without a parent; children of inactive parents are never reached
        // because inactive rows are not selected and the walk starts from the roots.
        return Build(null);

        ImmutableList<CategoryNodeModel> Build(Guid? parentId) =>
            byParent[parentId]
                .Select(r => new CategoryNodeModel(
                    r.Id, r.NameAz, r.NameEn, r.SlugAz, r.SlugEn, r.ImageKey, r.ProductCount, Build(r.Id)))
                .ToImmutableList();
    }
}

using BestSecret.Categories.Models;
using BestSecret.Categories.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Categories.Implementation.Queries;

internal sealed class GetAdminCategoryQuery(IBestSecretSingleOrDefaultQuery<AdminCategoryModel> query) : IGetAdminCategoryQuery
{
    private const string Sql = """
        SELECT c.id AS "Id",
               c.parent_id AS "ParentId",
               c.name_az AS "NameAz",
               c.name_en AS "NameEn",
               c.slug_az AS "SlugAz",
               c.slug_en AS "SlugEn",
               c.image_key AS "ImageKey",
               c.is_active AS "IsActive",
               c.sort_order AS "SortOrder"
        FROM categories c
        WHERE c.id = @id
        """;

    public Task<AdminCategoryModel?> QueryAsync(Guid id) => query.QueryAsync(Sql, new { id });
}

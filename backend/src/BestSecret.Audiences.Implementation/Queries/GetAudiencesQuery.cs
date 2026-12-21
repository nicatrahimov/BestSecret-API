using System.Collections.Immutable;
using BestSecret.Audiences.Models;
using BestSecret.Audiences.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Audiences.Implementation.Queries;

internal sealed class GetAudiencesQuery(IBestSecretQuery<AudienceModel> query) : IGetAudiencesQuery
{
    internal const string SelectSql = """
        SELECT a.id AS "Id",
               a.code AS "Code",
               a.name_az AS "NameAz",
               a.name_en AS "NameEn",
               a.slug_az AS "SlugAz",
               a.slug_en AS "SlugEn",
               a.tagline_az AS "TaglineAz",
               a.tagline_en AS "TaglineEn",
               a.image_key AS "ImageKey",
               (SELECT COUNT(*)
                FROM product_audiences pa
                JOIN products p ON p.id = pa.product_id
                WHERE pa.audience_id = a.id AND p.is_active)::int AS "ProductCount"
        FROM audiences a
        """;

    private const string Sql = SelectSql + "\nORDER BY a.sort_order";

    public Task<ImmutableList<AudienceModel>> QueryAsync() => query.QueryAsync(Sql);
}

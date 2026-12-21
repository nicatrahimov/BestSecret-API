using System.Collections.Immutable;
using BestSecret.Settings.Models;
using BestSecret.Settings.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Settings.Implementation.Queries;

internal sealed class GetAdminBannersQuery(IBestSecretQuery<AdminBannerModel> query) : IGetAdminBannersQuery
{
    internal const string SelectSql = """
        SELECT b.id AS "Id",
               b.sort_order AS "SortOrder",
               b.is_active AS "IsActive",
               b.title_az AS "TitleAz",
               b.title_en AS "TitleEn",
               b.subtitle_az AS "SubtitleAz",
               b.subtitle_en AS "SubtitleEn",
               b.button_text_az AS "ButtonTextAz",
               b.button_text_en AS "ButtonTextEn",
               b.link_url AS "LinkUrl",
               b.image_key AS "ImageKey"
        FROM banners b
        """;

    public Task<ImmutableList<AdminBannerModel>> QueryAsync() => query.QueryAsync(SelectSql + "\nORDER BY b.sort_order, b.created_at, b.id");
}

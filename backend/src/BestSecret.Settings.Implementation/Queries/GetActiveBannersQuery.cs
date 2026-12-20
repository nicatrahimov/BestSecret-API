using System.Collections.Immutable;
using BestSecret.Settings.Models;
using BestSecret.Settings.Queries;
using BestSecret.Sql.Queries;

namespace BestSecret.Settings.Implementation.Queries;

internal sealed class GetActiveBannersQuery(IBestSecretQuery<BannerModel> query) : IGetActiveBannersQuery
{
    private const string Sql = """
        SELECT b.id AS "Id",
               b.title_az AS "TitleAz",
               b.title_en AS "TitleEn",
               b.subtitle_az AS "SubtitleAz",
               b.subtitle_en AS "SubtitleEn",
               b.button_text_az AS "ButtonTextAz",
               b.button_text_en AS "ButtonTextEn",
               b.link_url AS "LinkUrl",
               b.image_key AS "ImageKey"
        FROM banners b
        WHERE b.is_active AND b.image_key IS NOT NULL
        ORDER BY b.sort_order, b.created_at, b.id
        """;

    public Task<ImmutableList<BannerModel>> QueryAsync() => query.QueryAsync(Sql);
}

using BestSecret.Settings.Commands;
using BestSecret.Settings.Exceptions;
using BestSecret.Settings.Implementation.Validators;
using BestSecret.Settings.Models;
using BestSecret.Sql.Commands;

namespace BestSecret.Settings.Implementation.Commands;

internal sealed class SaveBannerCommand(IBannerValidator validator, IBestSecretCommand command) : ISaveBannerCommand
{
    private const string InsertSql = """
        INSERT INTO banners (id, sort_order, is_active, title_az, title_en, subtitle_az, subtitle_en, button_text_az, button_text_en, link_url)
        VALUES (@Id, @SortOrder, @IsActive, @TitleAz, @TitleEn, @SubtitleAz, @SubtitleEn, @ButtonTextAz, @ButtonTextEn, @LinkUrl)
        """;
    private const string UpdateSql = """
        UPDATE banners
        SET sort_order = @SortOrder,
            is_active = @IsActive,
            title_az = @TitleAz,
            title_en = @TitleEn,
            subtitle_az = @SubtitleAz,
            subtitle_en = @SubtitleEn,
            button_text_az = @ButtonTextAz,
            button_text_en = @ButtonTextEn,
            link_url = @LinkUrl, updated_at = now()
        WHERE id = @Id
        """;

    public async Task<Guid> ExecuteAsync(Guid? bannerId, SaveBannerModel model)
    {
        var value = validator.Validate(model);
        var id = bannerId ?? Guid.CreateVersion7();
        var parameters = new { Id = id, value.SortOrder, value.IsActive, value.TitleAz, value.TitleEn, value.SubtitleAz, value.SubtitleEn, value.ButtonTextAz, value.ButtonTextEn, value.LinkUrl };
        if (await command.ExecuteAsync(bannerId.HasValue ? UpdateSql : InsertSql, parameters) == 0)
        {
            throw new BannerNotFoundException(id);
        }

        return id;
    }
}

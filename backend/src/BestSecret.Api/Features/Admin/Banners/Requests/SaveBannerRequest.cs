using BestSecret.Settings.Models;

namespace BestSecret.Api.Features.Admin.Banners.Requests;

public sealed record SaveBannerRequest(
    int SortOrder,
    bool IsActive,
    string? TitleAz,
    string? TitleEn,
    string? SubtitleAz,
    string? SubtitleEn,
    string? ButtonTextAz,
    string? ButtonTextEn,
    string? LinkUrl)
{
    public SaveBannerModel ToModel() => new(SortOrder, IsActive, TitleAz, TitleEn, SubtitleAz, SubtitleEn, ButtonTextAz, ButtonTextEn, LinkUrl);
}

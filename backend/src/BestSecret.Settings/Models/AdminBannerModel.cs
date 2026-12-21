namespace BestSecret.Settings.Models;

public sealed record AdminBannerModel(
    Guid Id,
    int SortOrder,
    bool IsActive,
    string? TitleAz,
    string? TitleEn,
    string? SubtitleAz,
    string? SubtitleEn,
    string? ButtonTextAz,
    string? ButtonTextEn,
    string? LinkUrl,
    string? ImageKey);

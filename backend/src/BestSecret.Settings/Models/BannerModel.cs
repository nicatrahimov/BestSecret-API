namespace BestSecret.Settings.Models;

public sealed record BannerModel(
    Guid Id,
    string? TitleAz,
    string? TitleEn,
    string? SubtitleAz,
    string? SubtitleEn,
    string? ButtonTextAz,
    string? ButtonTextEn,
    string? LinkUrl,
    string ImageKey);

using BestSecret.Settings.Exceptions;
using BestSecret.Settings.Models;

namespace BestSecret.Settings.Implementation.Validators;

internal sealed class BannerValidator : IBannerValidator
{
    public SaveBannerModel Validate(SaveBannerModel model)
    {
        var errors = new Dictionary<string, string[]>();
        var normalized = model with
        {
            TitleAz = Normalize(model.TitleAz, "titleAz", 150, errors),
            TitleEn = Normalize(model.TitleEn, "titleEn", 150, errors),
            SubtitleAz = Normalize(model.SubtitleAz, "subtitleAz", 300, errors),
            SubtitleEn = Normalize(model.SubtitleEn, "subtitleEn", 300, errors),
            ButtonTextAz = Normalize(model.ButtonTextAz, "buttonTextAz", 50, errors),
            ButtonTextEn = Normalize(model.ButtonTextEn, "buttonTextEn", 50, errors),
            LinkUrl = Normalize(model.LinkUrl, "linkUrl", 500, errors)
        };
        if (normalized.LinkUrl is { } link && !IsValidLink(link))
        {
            errors["linkUrl"] = ["Enter a site-relative path or an absolute HTTPS URL."];
        }

        if (errors.Count > 0)
        {
            throw new BannerValidationException(errors);
        }

        return normalized;
    }

    private bool IsValidLink(string link)
    {
        if (link.Contains('\\') || link.Any(char.IsControl))
        {
            return false;
        }

        return link.StartsWith('/') ? !link.StartsWith("//", StringComparison.Ordinal)
            : link.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(link, UriKind.Absolute, out var uri) && uri.Host.Length > 0;
    }

    private string? Normalize(string? value, string field, int limit, Dictionary<string, string[]> errors)
    {
        var trimmed = value?.Trim();
        if (trimmed?.Length > limit)
        {
            errors[field] = [$"Maximum length is {limit}."];
        }

        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}

using System.Text.RegularExpressions;

namespace BestSecret.Common.Text;

public static partial class Slug
{
    private const int MaxLength = 80;

    public static string From(string? text, string fallback)
    {
        var withoutApostrophes = (text ?? string.Empty).Replace("'", string.Empty).Replace("’", string.Empty);
        var normalized = SearchText.Normalize(withoutApostrophes);
        var slug = NonAlphanumericRun().Replace(normalized, "-").Trim('-');

        if (slug.Length > MaxLength)
        {
            slug = slug[..MaxLength].Trim('-');
        }

        return slug.Length == 0 ? fallback : slug;
    }

    public static string MakeUnique(string slug, IReadOnlySet<string> taken)
    {
        if (!taken.Contains(slug))
        {
            return slug;
        }

        for (var suffix = 2; ; suffix++)
        {
            var candidate = $"{slug}-{suffix}";
            if (!taken.Contains(candidate))
            {
                return candidate;
            }
        }
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumericRun();
}

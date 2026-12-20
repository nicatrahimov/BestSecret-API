using System.Text.RegularExpressions;
using BestSecret.Common.Text;

namespace BestSecret.Common.Implementation.Text;

internal sealed partial class SlugGenerator(ISearchTextBuilder searchText) : ISlugGenerator
{
    private const int MaxLength = 80;

    public string From(string? text, string fallback)
    {
        var normalized = searchText.Normalize(text);
        var slug = NonAlphanumericRun().Replace(normalized, "-").Trim('-');

        if (slug.Length > MaxLength)
        {
            slug = slug[..MaxLength].Trim('-');
        }

        return slug.Length == 0 ? fallback : slug;
    }

    public string MakeUnique(string slug, IReadOnlySet<string> taken)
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
    private partial Regex NonAlphanumericRun();
}

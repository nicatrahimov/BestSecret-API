using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using BestSecret.Common.Text;

namespace BestSecret.Common.Implementation.Text;

internal sealed partial class SearchTextBuilder : ISearchTextBuilder
{
    // Dropped (not turned into a separator) so "L’Occitane" and "L'Occitane" both become "loccitane".
    private const string Apostrophes = "'’‘ʼ`´";

    public string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        // ToLowerInvariant leaves 'İ' (U+0130) as is; FormD would turn it into 'I' + dot, so fold it first.
        var lowered = text.Replace('İ', 'i').ToLowerInvariant();
        var mapped = new StringBuilder(lowered.Length);
        foreach (var c in lowered.Where(ch => !Apostrophes.Contains(ch)))
        {
            mapped.Append(c switch
            {
                'ə' => 'e',
                'ı' => 'i',
                'ö' => 'o',
                'ü' => 'u',
                'ş' => 's',
                'ç' => 'c',
                'ğ' => 'g',
                _ => c
            });
        }

        var decomposed = mapped.ToString().Normalize(NormalizationForm.FormD);
        var stripped = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                stripped.Append(c);
            }
        }

        return WhitespaceRun().Replace(stripped.ToString(), " ").Trim();
    }

    public string Build(params IEnumerable<string?> parts)
    {
        return string.Join(' ', parts.Select(Normalize).Where(p => p.Length > 0));
    }

    public ImmutableList<string> Tokens(string? query)
    {
        return Normalize(query)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToImmutableList();
    }

    [GeneratedRegex(@"\s+")]
    private partial Regex WhitespaceRun();
}

using System.Collections.Immutable;

namespace BestSecret.Common.Text;

public interface ISearchTextBuilder
{
    string Normalize(string? text);

    string Build(params IEnumerable<string?> parts);

    ImmutableList<string> Tokens(string? query);
}

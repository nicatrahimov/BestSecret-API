namespace BestSecret.Common.Text;

public interface ISlugGenerator
{
    string From(string? text, string fallback);

    string MakeUnique(string slug, IReadOnlySet<string> taken);
}

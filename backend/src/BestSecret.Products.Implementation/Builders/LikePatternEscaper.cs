namespace BestSecret.Products.Implementation.Builders;

internal sealed class LikePatternEscaper : ILikePatternEscaper
{
    public string Escape(string token) =>
        token.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}

namespace BestSecret.Products.Implementation.Builders;

internal interface ILikePatternEscaper
{
    /// <summary>Escapes <c>\</c>, <c>%</c> and <c>_</c> so the text matches literally inside a LIKE pattern.</summary>
    string Escape(string token);
}

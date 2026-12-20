using BestSecret.Common.Text;

namespace BestSecret.Common.Tests;

public sealed class SearchTextTests
{
    [Theory]
    [InlineData("ƏTİR", "etir")]
    [InlineData("Ətirlər", "etirler")]
    [InlineData("Althaïr", "althair")]
    [InlineData("Kérastase", "kerastase")]
    [InlineData("  Dəriyə   qulluq ", "deriye qulluq")]
    [InlineData("L’Occitane", "loccitane")]
    [InlineData("L'Occitane", "loccitane")]
    [InlineData("Pro Filt’r", "pro filtr")]
    [InlineData(null, "")]
    public void Normalize_FoldsAzerbaijaniLettersAndAccents(string? input, string expected)
    {
        Assert.Equal(expected, SearchText.Normalize(input));
    }

    [Fact]
    public void Tokens_SplitsNormalizedQuery()
    {
        Assert.Equal(["dior", "sauvage"], SearchText.Tokens("  Dior  SAUVAGE "));
    }

    [Fact]
    public void Build_JoinsNormalizedNonEmptyParts()
    {
        Assert.Equal("etir dior", SearchText.Build("Ətir", null, "", "  DIOR "));
    }
}

using BestSecret.Common.Text;

namespace BestSecret.Common.Tests;

public sealed class SlugTests
{
    [Theory]
    [InlineData("Kişi ətirləri", "x", "kisi-etirleri")]
    [InlineData("L’Occitane Shea Butter", "x", "loccitane-shea-butter")]
    [InlineData("Parfums de Marly Althaïr", "x", "parfums-de-marly-althair")]
    [InlineData("!!!", "product", "product")]
    [InlineData("🌸🌸", "category", "category")]
    public void From_BuildsSlug(string text, string fallback, string expected)
    {
        Assert.Equal(expected, Slug.From(text, fallback));
    }

    [Fact]
    public void From_TruncatesTo80Characters()
    {
        Assert.Equal(80, Slug.From(new string('a', 100), "x").Length);
    }

    [Fact]
    public void MakeUnique_ReturnsSlugWhenFree()
    {
        Assert.Equal("dior", Slug.MakeUnique("dior", new HashSet<string>()));
    }

    [Fact]
    public void MakeUnique_AppendsFirstFreeSuffix()
    {
        Assert.Equal("dior-2", Slug.MakeUnique("dior", new HashSet<string> { "dior" }));
        Assert.Equal("dior-3", Slug.MakeUnique("dior", new HashSet<string> { "dior", "dior-2" }));
    }
}

using BestSecret.Common.Implementation.Text;

namespace BestSecret.Common.Tests;

public sealed class SlugGeneratorTests
{
    private readonly SlugGenerator _generator = new(new SearchTextBuilder());

    [Theory]
    [InlineData("Kişi ətirləri", "x", "kisi-etirleri")]
    [InlineData("L’Occitane Shea Butter", "x", "loccitane-shea-butter")]
    [InlineData("Parfums de Marly Althaïr", "x", "parfums-de-marly-althair")]
    [InlineData("Qığılcım", "x", "qigilcim")]
    [InlineData("!!!", "product", "product")]
    [InlineData("🌸🌸", "category", "category")]
    public void From_BuildsSlug(string text, string fallback, string expected)
    {
        Assert.Equal(expected, _generator.From(text, fallback));
    }

    [Fact]
    public void From_TruncatesTo80Characters()
    {
        Assert.Equal(80, _generator.From(new string('a', 100), "x").Length);
    }

    [Fact]
    public void From_Null_GivesFallback()
    {
        Assert.Equal("product", _generator.From(null, "product"));
    }

    [Fact]
    public void From_TruncationNeverLeavesTrailingDash()
    {
        var slug = _generator.From(new string('a', 79) + " bbb", "x");

        Assert.Equal(new string('a', 79), slug);
    }

    [Fact]
    public void MakeUnique_ReturnsSlugWhenFree()
    {
        Assert.Equal("dior", _generator.MakeUnique("dior", new HashSet<string>()));
    }

    [Fact]
    public void MakeUnique_AppendsFirstFreeSuffix()
    {
        Assert.Equal("dior-2", _generator.MakeUnique("dior", new HashSet<string> { "dior" }));
        Assert.Equal("dior-3", _generator.MakeUnique("dior", new HashSet<string> { "dior", "dior-2" }));
    }
}

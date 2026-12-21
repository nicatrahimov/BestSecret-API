using BestSecret.Products.Implementation.Builders;

namespace BestSecret.Products.Tests.Builders;

public sealed class LikePatternEscaperTests
{
    private readonly LikePatternEscaper _escaper = new();

    [Theory]
    [InlineData("chanel", "chanel")]
    [InlineData(@"50%_off", @"50\%\_off")]
    [InlineData(@"a\b", @"a\\b")]
    [InlineData(@"\%_", @"\\\%\_")]
    [InlineData("", "")]
    public void Backslash_percent_and_underscore_are_escaped(string token, string expected)
    {
        Assert.Equal(expected, _escaper.Escape(token));
    }
}

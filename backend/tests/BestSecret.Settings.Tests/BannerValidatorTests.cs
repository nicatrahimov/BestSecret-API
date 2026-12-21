using BestSecret.Settings.Exceptions;
using BestSecret.Settings.Implementation.Validators;
using BestSecret.Settings.Models;

namespace BestSecret.Settings.Tests;

public sealed class BannerValidatorTests
{
    private readonly BannerValidator _validator = new();
    private readonly SaveBannerModel _model = new(0, true, null, null, null, null, null, null, null);

    [Theory]
    [InlineData("/kateqoriya/x")]
    [InlineData("https://x.az")]
    public void Accepts_storefront_links(string link)
    {
        var result = _validator.Validate(_model with { TitleAz = "  ", LinkUrl = link });
        Assert.Equal(link, result.LinkUrl);
        Assert.Null(result.TitleAz);
    }

    [Theory]
    [InlineData("//other.example")]
    [InlineData("/\\other.example")]
    [InlineData("/\t/other.example")]
    [InlineData("javascript:alert(1)")]
    [InlineData("http://x.az")]
    public void Rejects_invalid_links(string link)
    {
        var error = Assert.Throws<BannerValidationException>(() => _validator.Validate(_model with { LinkUrl = link }));
        Assert.Contains("linkUrl", error.Errors.Keys);
    }

    [Fact]
    public void Returns_each_field_exceeding_its_limit()
    {
        var model = new SaveBannerModel(1, true, new('a', 151), new('a', 151), new('a', 301), new('a', 301),
            new('a', 51), new('a', 51), "/" + new string('a', 500));
        var error = Assert.Throws<BannerValidationException>(() => _validator.Validate(model));
        Assert.Equal(7, error.Errors.Count);
    }
}

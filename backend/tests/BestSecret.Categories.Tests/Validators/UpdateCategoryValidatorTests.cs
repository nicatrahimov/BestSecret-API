using BestSecret.Categories.Implementation.Validators;
using BestSecret.Categories.Models;

namespace BestSecret.Categories.Tests.Validators;

public sealed class UpdateCategoryValidatorTests
{
    private readonly UpdateCategoryValidator _validator = new(new CreateCategoryValidator());

    private UpdateCategoryModel Model(string nameAz = "Ətir", string nameEn = "Perfume", string slugAz = "etir", string slugEn = "perfume") =>
        new(null, nameAz, nameEn, slugAz, slugEn, true);

    [Fact]
    public void Valid_model_has_no_errors()
    {
        Assert.Empty(_validator.Validate(Model()));
    }

    [Fact]
    public void Name_rules_are_applied()
    {
        var errors = _validator.Validate(Model(nameAz: " ", nameEn: new string('x', 101)));

        Assert.Equal(["Name is required."], errors["nameAz"]);
        Assert.Equal(["Name must be at most 100 characters."], errors["nameEn"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Upper")]
    [InlineData("two words")]
    [InlineData("-lead")]
    [InlineData("trail-")]
    [InlineData("dou--ble")]
    [InlineData("ətir")]
    public void Malformed_slug_is_rejected_under_its_key(string slug)
    {
        var errors = _validator.Validate(Model(slugAz: slug));

        Assert.Contains("slugAz", errors.Keys);
        Assert.DoesNotContain("slugEn", errors.Keys);
    }

    [Fact]
    public void Slug_over_80_characters_is_rejected()
    {
        var errors = _validator.Validate(Model(slugEn: new string('a', 81)));

        Assert.Equal(["Slug must be at most 80 characters."], errors["slugEn"]);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("kisi-etirleri-2")]
    [InlineData("0-9")]
    public void Well_formed_slug_is_accepted(string slug)
    {
        Assert.Empty(_validator.Validate(Model(slugAz: slug, slugEn: slug)));
    }
}

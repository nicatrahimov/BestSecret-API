using BestSecret.Categories.Implementation.Validators;
using BestSecret.Categories.Models;

namespace BestSecret.Categories.Tests.Validators;

public sealed class CreateCategoryValidatorTests
{
    private readonly CreateCategoryValidator _validator = new();

    private CreateCategoryModel Model(string nameAz = "Ətir", string nameEn = "Perfume") =>
        new(null, nameAz, nameEn, 0, true);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_name_is_required(string? name)
    {
        var errors = _validator.Validate(Model(nameAz: name!));

        Assert.Equal(["Name is required."], errors["nameAz"]);
        Assert.DoesNotContain("nameEn", errors.Keys);
    }

    [Fact]
    public void Name_over_100_characters_after_trimming_is_rejected()
    {
        var errors = _validator.Validate(Model(nameEn: new string('x', 101)));

        Assert.Equal(["Name must be at most 100 characters."], errors["nameEn"]);
    }

    [Fact]
    public void Name_of_100_characters_with_padding_is_accepted()
    {
        var errors = _validator.Validate(Model(nameEn: " " + new string('x', 100) + " "));

        Assert.Empty(errors);
    }

    [Fact]
    public void Both_names_are_reported_together()
    {
        var errors = _validator.Validate(Model(nameAz: "", nameEn: ""));

        Assert.Equal(["nameAz", "nameEn"], errors.Keys);
    }

    [Fact]
    public void Valid_model_has_no_errors()
    {
        Assert.Empty(_validator.Validate(Model()));
    }
}

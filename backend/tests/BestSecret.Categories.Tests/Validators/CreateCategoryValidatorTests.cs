using BestSecret.Categories.Implementation.Validators;

namespace BestSecret.Categories.Tests.Validators;

public sealed class CategoryNameValidatorTests
{
    private readonly CategoryNameValidator _validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_name_is_required(string? name)
    {
        var errors = new Dictionary<string, string[]>();

        _validator.Validate(errors, "nameAz", name);

        Assert.Equal(["Name is required."], errors["nameAz"]);
    }

    [Fact]
    public void Name_over_100_characters_after_trimming_is_rejected()
    {
        var errors = new Dictionary<string, string[]>();

        _validator.Validate(errors, "nameEn", new string('x', 101));

        Assert.Equal(["Name must be at most 100 characters."], errors["nameEn"]);
    }

    [Fact]
    public void Name_of_100_characters_with_padding_is_accepted()
    {
        var errors = new Dictionary<string, string[]>();

        _validator.Validate(errors, "nameEn", " " + new string('x', 100) + " ");

        Assert.Empty(errors);
    }

    [Fact]
    public void Existing_errors_for_other_keys_are_kept()
    {
        var errors = new Dictionary<string, string[]> { ["parentId"] = ["bad"] };

        _validator.Validate(errors, "nameAz", "");

        Assert.Equal(["parentId", "nameAz"], errors.Keys);
    }
}

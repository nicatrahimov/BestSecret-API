using BestSecret.Admins.Implementation.Validators;

namespace BestSecret.Admins.Tests.Validators;

public sealed class AdminUserValidatorTests
{
    private readonly AdminUserValidator _validator = new();

    [Theory]
    [InlineData("ab", false)]
    [InlineData("abc", true)]
    [InlineData("a.b_c-d", true)]
    [InlineData("bad name", false)]
    [InlineData("abc\n", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Username_rules(string? username, bool valid)
    {
        var errors = _validator.ValidateUsername(username);

        Assert.Equal(valid, errors.Count == 0);
        if (!valid)
        {
            Assert.Equal("Username must be 3–50 characters: letters, digits, '.', '_' or '-'.", errors["username"].Single());
        }
    }

    [Fact]
    public void Username_of_50_characters_is_valid_and_51_is_not()
    {
        Assert.Empty(_validator.ValidateUsername(new string('a', 50)));
        Assert.Single(_validator.ValidateUsername(new string('a', 51)));
    }

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void Password_length_rules(int length, bool valid)
    {
        var errors = _validator.ValidatePassword(new string('p', length), "newPassword");

        Assert.Equal(valid, errors.Count == 0);
        if (!valid)
        {
            Assert.Equal("Password must be 10–128 characters.", errors["newPassword"].Single());
        }
    }

    [Fact]
    public void Missing_password_is_invalid()
    {
        Assert.Single(_validator.ValidatePassword(null, "password"));
    }
}

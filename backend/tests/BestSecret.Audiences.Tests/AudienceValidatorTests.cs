using BestSecret.Audiences.Implementation.Validators;
using BestSecret.Audiences.Models;

namespace BestSecret.Audiences.Tests;

public sealed class AudienceValidatorTests
{
    private readonly AudienceValidator _validator = new();
    private readonly UpdateAudienceModel _model = new("Az", "En", null, null);

    [Theory]
    [InlineData("nameAz", " ")]
    [InlineData("nameEn", "")]
    [InlineData("nameAz", 101)]
    [InlineData("nameEn", 101)]
    [InlineData("taglineAz", 201)]
    [InlineData("taglineEn", 201)]
    public void Invalid_fields_have_camel_case_keys(string key, object input)
    {
        var value = input is int length ? new string('x', length) : (string)input;
        var model = key switch
        {
            "nameAz" => _model with { NameAz = value },
            "nameEn" => _model with { NameEn = value },
            "taglineAz" => _model with { TaglineAz = value },
            "taglineEn" => _model with { TaglineEn = value },
            _ => throw new ArgumentOutOfRangeException(nameof(key))
        };

        Assert.Equal(key, Assert.Single(_validator.Validate(model)).Key);
    }

    [Fact]
    public void Valid_model_passes() => Assert.Empty(_validator.Validate(_model));
}

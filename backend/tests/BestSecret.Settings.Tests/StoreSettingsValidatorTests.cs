using BestSecret.Settings.Implementation.Validators;
using BestSecret.Settings.Models;

namespace BestSecret.Settings.Tests;

public sealed class StoreSettingsValidatorTests
{
    private readonly StoreSettingsValidator _validator = new();
    private readonly UpdateStoreSettingsModel _model = new("994703408434", null, null, null, null, null, null, null);

    [Theory]
    [InlineData("whatsappNumber", "+994 70")]
    [InlineData("whatsappNumber", "1234567")]
    [InlineData("whatsappNumber", "1234567890123456")]
    [InlineData("whatsappNumber", "１２３４５６７８")]
    [InlineData("email", "bad")]
    [InlineData("instagramUrl", "ftp://example.com")]
    [InlineData("facebookUrl", "/relative")]
    [InlineData("tiktokUrl", "https:example.com")]
    [InlineData("phoneDisplay", 31)]
    [InlineData("addressAz", 301)]
    [InlineData("addressEn", 301)]
    public void Invalid_fields_have_camel_case_keys(string key, object input)
    {
        var value = input is int length ? new string('x', length) : (string)input;
        var model = key switch
        {
            "whatsappNumber" => _model with { WhatsappNumber = value },
            "phoneDisplay" => _model with { PhoneDisplay = value },
            "email" => _model with { Email = value },
            "addressAz" => _model with { AddressAz = value },
            "addressEn" => _model with { AddressEn = value },
            "instagramUrl" => _model with { InstagramUrl = value },
            "facebookUrl" => _model with { FacebookUrl = value },
            "tiktokUrl" => _model with { TiktokUrl = value },
            _ => throw new ArgumentOutOfRangeException(nameof(key))
        };

        Assert.Equal(key, Assert.Single(_validator.Validate(model)).Key);
    }

    [Fact]
    public void Valid_model_passes() => Assert.Empty(_validator.Validate(_model));
}

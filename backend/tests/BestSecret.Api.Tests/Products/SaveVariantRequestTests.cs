using System.ComponentModel.DataAnnotations;
using System.Globalization;
using BestSecret.Api.Features.Admin.Products.Requests;

namespace BestSecret.Api.Tests.Products;

public sealed class SaveVariantRequestTests
{
    private List<ValidationResult> Validate(SaveVariantRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);

        return results;
    }

    [Theory]
    [InlineData("#aabbcc", true)]
    [InlineData("#AABB09", true)]
    [InlineData("aabbcc", false)]
    [InlineData("#abc", false)]
    public void Color_hex_must_be_six_hex_digits(string hex, bool valid)
    {
        var errors = Validate(new SaveVariantRequest { Price = 1m, ColorHex = hex });

        Assert.Equal(valid, errors.Count == 0);
    }

    [Theory]
    [InlineData("0", false)]
    [InlineData("0.01", true)]
    [InlineData("99999999.99", true)]
    [InlineData("100000000", false)]
    public void Price_range(string price, bool valid)
    {
        Assert.Equal(valid, Validate(new SaveVariantRequest { Price = decimal.Parse(price, CultureInfo.InvariantCulture) }).Count == 0);
    }

    [Theory]
    [InlineData("-0.01", false)]
    [InlineData("0", true)]
    [InlineData("100000000", false)]
    public void Sale_price_range(string price, bool valid)
    {
        Assert.Equal(valid, Validate(new SaveVariantRequest { Price = 1m, SalePrice = decimal.Parse(price, CultureInfo.InvariantCulture) }).Count == 0);
    }
}

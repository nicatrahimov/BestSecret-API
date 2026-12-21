using System.ComponentModel.DataAnnotations;
using BestSecret.Api.Features.Admin.Products.Requests;

namespace BestSecret.Api.Tests.Products;

public sealed class SaveProductRequestTests
{
    private List<ValidationResult> Validate(SaveProductRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);

        return results;
    }

    private SaveProductRequest Valid() => new()
    {
        Brand = "Chanel",
        NameAz = "Ətir",
        NameEn = "Perfume",
        CategoryIds = [Guid.NewGuid()],
        AudienceIds = [Guid.NewGuid()],
        Variants = [new SaveVariantRequest { Price = 10m }]
    };

    [Fact]
    public void Valid_request_has_no_errors()
    {
        Assert.Empty(Validate(Valid()));
    }

    [Fact]
    public void Null_variant_gives_an_error_keyed_variants()
    {
        var request = Valid() with { Variants = [new SaveVariantRequest { Price = 10m }, null!] };

        var error = Assert.Single(Validate(request));

        Assert.Equal(["variants"], error.MemberNames);
    }

    [Fact]
    public void Null_category_and_audience_ids_give_errors_keyed_by_their_lists()
    {
        var request = Valid() with { CategoryIds = [null], AudienceIds = [Guid.NewGuid(), null] };

        var keys = Validate(request).SelectMany(r => r.MemberNames).Order().ToList();

        Assert.Equal(["audienceIds", "categoryIds"], keys);
    }

    [Theory]
    [InlineData("Bad Slug")]
    [InlineData("-lead")]
    [InlineData("double--hyphen")]
    [InlineData("UPPER")]
    public void Bad_slug_gives_the_slugAz_key(string slug)
    {
        var error = Assert.Single(Validate(Valid() with { SlugAz = slug }));

        Assert.Equal(["SlugAz"], error.MemberNames);
    }

    [Fact]
    public void Good_slug_and_empty_variants_and_missing_brand_are_checked()
    {
        var request = Valid() with { SlugEn = "good-slug-1", Brand = null, Variants = [] };

        var keys = Validate(request).SelectMany(r => r.MemberNames).Order().ToList();

        Assert.Equal(["Brand", "Variants"], keys);
    }

    [Fact]
    public void Too_many_variants_are_rejected()
    {
        var variants = Enumerable.Range(0, 51).Select(_ => new SaveVariantRequest { Price = 1m }).ToList();

        Assert.Contains(Validate(Valid() with { Variants = variants }), r => r.MemberNames.Contains("Variants"));
    }

    [Fact]
    public void Maps_to_the_model_with_variant_fields()
    {
        var category = Guid.NewGuid();
        var variantId = Guid.NewGuid();
        var request = Valid() with
        {
            CategoryIds = [category],
            IsFeatured = true,
            SortOrder = 4,
            Variants = [new SaveVariantRequest { Id = variantId, Volume = "50 ml", Price = 10m, SalePrice = 5m, InStock = false, IsDefault = true }]
        };

        var model = request.ToModel();

        Assert.Equal(("Chanel", "Ətir", "Perfume", true, 4), (model.Brand, model.NameAz, model.NameEn, model.IsFeatured, model.SortOrder));
        Assert.Equal([category], model.CategoryIds);
        var variant = Assert.Single(model.Variants);
        Assert.Equal((variantId, "50 ml", 10m, 5m, false, true), (variant.Id, variant.Volume, variant.Price, variant.SalePrice, variant.InStock, variant.IsDefault));
    }
}

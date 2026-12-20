using System.Collections.Immutable;
using BestSecret.Products.Implementation.Validators;
using BestSecret.Products.Models;

namespace BestSecret.Products.Tests.Validators;

public sealed class SaveProductValidatorTests
{
    private readonly SaveProductValidator _validator = new(new ActiveProductRules());

    private SaveVariantModel Variant(
        Guid? id = null, decimal price = 100m, decimal? salePrice = null, string? colorHex = null, bool isDefault = true) =>
        new(id, "50 ml", null, null, null, colorHex, price, salePrice, true, isDefault);

    private SaveProductModel Product(
        string brand = "Chanel",
        string nameAz = "Ad",
        string nameEn = "Name",
        bool isActive = true,
        ImmutableList<Guid>? categoryIds = null,
        ImmutableList<Guid>? audienceIds = null,
        ImmutableList<SaveVariantModel>? variants = null) =>
        new(brand, nameAz, nameEn, null, null, null, null, isActive, false, false, false, 0, null,
            categoryIds ?? [Guid.NewGuid()], audienceIds ?? [Guid.NewGuid()], variants ?? [Variant()]);

    [Fact]
    public void Valid_active_product_has_no_errors()
    {
        var errors = _validator.Validate(Product());

        Assert.Empty(errors);
    }

    [Fact]
    public void Inactive_draft_with_one_name_and_no_categories_or_audiences_is_allowed()
    {
        var errors = _validator.Validate(Product(
            isActive: false, nameEn: "", categoryIds: [], audienceIds: []));

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_brand_is_required(string brand)
    {
        var errors = _validator.Validate(Product(brand: brand));

        Assert.Equal(["Brand is required."], errors["brand"]);
    }

    [Fact]
    public void Brand_over_100_characters_is_rejected()
    {
        var errors = _validator.Validate(Product(brand: new string('b', 101)));

        Assert.Equal(["Brand must be at most 100 characters."], errors["brand"]);
    }

    [Fact]
    public void Brand_of_100_characters_is_accepted()
    {
        var errors = _validator.Validate(Product(brand: new string('b', 100)));

        Assert.DoesNotContain("brand", errors.Keys);
    }

    [Fact]
    public void Draft_without_any_name_reports_both_names()
    {
        var errors = _validator.Validate(Product(isActive: false, nameAz: " ", nameEn: ""));

        Assert.Equal(["At least one name is required."], errors["nameAz"]);
        Assert.Equal(["At least one name is required."], errors["nameEn"]);
    }

    [Fact]
    public void Names_over_200_characters_are_rejected()
    {
        var errors = _validator.Validate(Product(nameAz: new string('a', 201), nameEn: new string('e', 201)));

        Assert.Equal(["Name must be at most 200 characters."], errors["nameAz"]);
        Assert.Equal(["Name must be at most 200 characters."], errors["nameEn"]);
    }

    [Fact]
    public void Active_product_needs_both_names()
    {
        var errors = _validator.Validate(Product(nameAz: "Ad", nameEn: ""));

        Assert.Equal(["An active product needs both names."], errors["nameEn"]);
        Assert.DoesNotContain("nameAz", errors.Keys);
    }

    [Fact]
    public void Active_product_needs_a_category_and_an_audience()
    {
        var errors = _validator.Validate(Product(categoryIds: [], audienceIds: []));

        Assert.Equal(["An active product needs at least one category."], errors["categoryIds"]);
        Assert.Equal(["An active product needs at least one audience."], errors["audienceIds"]);
    }

    [Fact]
    public void Product_without_variants_is_rejected()
    {
        var errors = _validator.Validate(Product(variants: []));

        Assert.Equal(["A product needs between 1 and 50 variants."], errors["variants"]);
    }

    [Fact]
    public void Product_with_more_than_50_variants_is_rejected()
    {
        var variants = Enumerable.Range(0, 51).Select(_ => Variant(isDefault: false)).ToImmutableList();

        var errors = _validator.Validate(Product(variants: variants));

        Assert.Equal(["A product needs between 1 and 50 variants."], errors["variants"]);
    }

    [Fact]
    public void More_than_one_default_variant_is_rejected()
    {
        var errors = _validator.Validate(Product(variants: [Variant(), Variant()]));

        Assert.Equal(["At most one variant can be the default."], errors["variants"]);
    }

    [Fact]
    public void Zero_default_variants_is_allowed()
    {
        var errors = _validator.Validate(Product(variants: [Variant(isDefault: false)]));

        Assert.Empty(errors);
    }

    [Fact]
    public void Duplicate_variant_id_is_reported_on_the_second_variant()
    {
        var id = Guid.NewGuid();

        var errors = _validator.Validate(Product(variants: [Variant(id, isDefault: false), Variant(id, isDefault: false)]));

        Assert.Equal(["Variant id is used more than once."], errors["variants[1].id"]);
        Assert.DoesNotContain("variants[0].id", errors.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(100_000_000)]
    public void Price_out_of_range_is_rejected(int price)
    {
        var errors = _validator.Validate(Product(variants: [Variant(price: price)]));

        Assert.Equal(["Price must be greater than 0 and at most 99999999.99."], errors["variants[0].price"]);
    }

    [Fact]
    public void Price_with_three_decimals_is_rejected()
    {
        var errors = _validator.Validate(Product(variants: [Variant(price: 10.005m)]));

        Assert.Equal(["Price can have at most 2 decimals."], errors["variants[0].price"]);
    }

    [Fact]
    public void Price_at_the_maximum_is_accepted()
    {
        var errors = _validator.Validate(Product(variants: [Variant(price: 99_999_999.99m)]));

        Assert.Empty(errors);
    }

    [Fact]
    public void Negative_sale_price_is_rejected()
    {
        var errors = _validator.Validate(Product(variants: [Variant(salePrice: -1m)]));

        Assert.Equal(["Sale price cannot be negative."], errors["variants[0].salePrice"]);
    }

    [Fact]
    public void Sale_price_with_three_decimals_is_rejected()
    {
        var errors = _validator.Validate(Product(variants: [Variant(salePrice: 50.123m)]));

        Assert.Equal(["Sale price can have at most 2 decimals."], errors["variants[0].salePrice"]);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(150)]
    public void Sale_price_must_be_lower_than_price(int salePrice)
    {
        var errors = _validator.Validate(Product(variants: [Variant(price: 100m, salePrice: salePrice)]));

        Assert.Equal(["Sale price must be lower than the price."], errors["variants[0].salePrice"]);
    }

    [Fact]
    public void Sale_price_below_price_is_accepted()
    {
        var errors = _validator.Validate(Product(variants: [Variant(price: 250m, salePrice: 199m)]));

        Assert.Empty(errors);
    }

    [Fact]
    public void Sale_price_is_not_compared_when_price_is_invalid()
    {
        var errors = _validator.Validate(Product(variants: [Variant(price: 0m, salePrice: 5m)]));

        Assert.Contains("variants[0].price", errors.Keys);
        Assert.DoesNotContain("variants[0].salePrice", errors.Keys);
    }

    [Theory]
    [InlineData("#aabbcc")]
    [InlineData("#AABB09")]
    [InlineData(" #aabbcc ")]
    [InlineData("")]
    [InlineData(null)]
    public void Valid_or_missing_color_hex_is_accepted(string? colorHex)
    {
        var errors = _validator.Validate(Product(variants: [Variant(colorHex: colorHex)]));

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("red")]
    [InlineData("#abc")]
    [InlineData("#gggggg")]
    [InlineData("aabbcc")]
    public void Malformed_color_hex_is_rejected(string colorHex)
    {
        var errors = _validator.Validate(Product(variants: [Variant(colorHex: colorHex)]));

        Assert.Equal(["Color must look like #aabbcc."], errors["variants[0].colorHex"]);
    }

    [Fact]
    public void All_errors_are_collected_in_one_result()
    {
        var errors = _validator.Validate(Product(
            brand: "", nameAz: "", nameEn: "", categoryIds: [], audienceIds: [],
            variants: [Variant(price: 0m, colorHex: "x")]));

        Assert.Equal(
            ["audienceIds", "brand", "categoryIds", "nameAz", "nameEn", "variants[0].colorHex", "variants[0].price"],
            errors.Keys.Order());
    }
}

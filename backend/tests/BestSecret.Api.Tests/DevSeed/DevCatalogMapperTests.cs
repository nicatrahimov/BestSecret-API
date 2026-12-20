using BestSecret.Api.DevSeed;
using BestSecret.Api.DevSeed.Entries;

namespace BestSecret.Api.Tests.DevSeed;

public sealed class DevCatalogMapperTests
{
    private readonly DevCatalogMapper _mapper = new();
    private readonly Guid _perfumeId = Guid.CreateVersion7();
    private readonly Guid _womenId = Guid.CreateVersion7();
    private readonly Guid _audienceId = Guid.CreateVersion7();

    private IReadOnlyDictionary<string, Guid> Categories() =>
        new Dictionary<string, Guid> { ["perfume"] = _perfumeId, ["women"] = _womenId };

    private IReadOnlyDictionary<string, Guid> Audiences() => new Dictionary<string, Guid> { ["women"] = _audienceId };

    private ProductEntry Product(
        string[]? categoryKeys = null, string[]? audienceCodes = null, VariantEntry[]? variants = null) =>
        new("ref-1", "Chanel", "Ətir", "Perfume", "Təsvir", null, true, true, false, true,
            [.. categoryKeys ?? ["perfume"]], [.. audienceCodes ?? ["women"]], ["http://img"],
            [.. variants ?? [new VariantEntry("50 ml", "Qırmızı", "Red", "R1", "#aabbcc", 250m, 199m, true, true)]]);

    [Fact]
    public void Root_category_has_no_parent_and_copies_names()
    {
        var model = _mapper.ToCategory(new CategoryEntry("perfume", null, "Ətir", "Perfume"), 0, Categories());

        Assert.Null(model.ParentId);
        Assert.Equal(("Ətir", "Perfume", true), (model.NameAz, model.NameEn, model.IsActive));
    }

    [Fact]
    public void Child_category_resolves_its_parent_key_to_the_created_id()
    {
        var model = _mapper.ToCategory(new CategoryEntry("women", "perfume", "Qadın", "Women"), 1, Categories());

        Assert.Equal(_perfumeId, model.ParentId);
    }

    [Fact]
    public void Unknown_parent_key_is_a_seed_file_error()
    {
        Assert.Throws<KeyNotFoundException>(
            () => _mapper.ToCategory(new CategoryEntry("x", "missing", "A", "B"), 0, Categories()));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(9, 10)]
    public void Category_sort_order_is_the_one_based_position(int position, int sortOrder)
    {
        var model = _mapper.ToCategory(new CategoryEntry("perfume", null, "A", "B"), position, Categories());

        Assert.Equal(sortOrder, model.SortOrder);
    }

    [Fact]
    public void Product_fields_are_copied_without_explicit_slugs()
    {
        var model = _mapper.ToProduct(Product(), 4, Categories(), Audiences());

        Assert.Equal(("Chanel", "Ətir", "Perfume", "Təsvir", null), (model.Brand, model.NameAz, model.NameEn, model.DescriptionAz, model.DescriptionEn));
        Assert.Equal((null, null, "ref-1"), (model.SlugAz, model.SlugEn, model.ExternalRef));
        Assert.Equal((true, true, false, true), (model.IsActive, model.IsFeatured, model.IsBestSeller, model.IsNew));
        Assert.Equal(5, model.SortOrder);
    }

    [Fact]
    public void Product_category_keys_and_audience_codes_are_resolved_to_ids_in_order()
    {
        var model = _mapper.ToProduct(Product(["women", "perfume"], ["women"]), 0, Categories(), Audiences());

        Assert.Equal([_womenId, _perfumeId], model.CategoryIds);
        Assert.Equal([_audienceId], model.AudienceIds);
    }

    [Fact]
    public void Unknown_category_key_or_audience_code_is_a_seed_file_error()
    {
        Assert.Throws<KeyNotFoundException>(() => _mapper.ToProduct(Product(["missing"]), 0, Categories(), Audiences()));
        Assert.Throws<KeyNotFoundException>(() => _mapper.ToProduct(Product(audienceCodes: ["missing"]), 0, Categories(), Audiences()));
    }

    [Fact]
    public void Variants_are_new_variants_with_all_values_copied()
    {
        var model = _mapper.ToProduct(Product(), 0, Categories(), Audiences());

        var variant = Assert.Single(model.Variants);
        Assert.Null(variant.Id);
        Assert.Equal(("50 ml", "Qırmızı", "Red", "R1", "#aabbcc"), (variant.Volume, variant.ColorAz, variant.ColorEn, variant.ColorCode, variant.ColorHex));
        Assert.Equal((250m, 199m, true, true), (variant.Price, variant.SalePrice, variant.InStock, variant.IsDefault));
    }
}

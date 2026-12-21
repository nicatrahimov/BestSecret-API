using BestSecret.Common.Implementation.Text;
using BestSecret.Products.Implementation.Composers;

namespace BestSecret.Products.Tests.Composers;

public sealed class ProductSearchTextComposerTests
{
    private readonly ProductSearchTextComposer _composer = new(new SearchTextBuilder());

    [Fact]
    public void Combines_brand_names_variants_and_category_names_normalized()
    {
        var text = _composer.Compose(new ProductSearchTextParts(
            "Chanel", "Ətir", "Perfume",
            [new SearchVariantPart("50 ml", "Qırmızı", "Red", "R1")],
            [new SearchCategoryPart("Qadın", "Women", "Ətirlər", "Perfumes")]));

        Assert.Equal("chanel etir perfume 50 ml qirmizi red r1 qadin women etirler perfumes", text);
    }

    [Fact]
    public void Skips_null_and_blank_parts()
    {
        var text = _composer.Compose(new ProductSearchTextParts(
            "Chanel", "", "Perfume", [new SearchVariantPart(null, "50 ml", null, null)], [new SearchCategoryPart("Women", null, null, null)]));

        Assert.Equal("chanel perfume 50 ml women", text);
    }

    [Fact]
    public void Flattens_variants_then_categories_field_by_field_in_order()
    {
        var text = _composer.Compose(new ProductSearchTextParts(
            "b", "a", "n",
            [new SearchVariantPart("v1", "az1", "en1", "c1"), new SearchVariantPart("v2", "az2", "en2", "c2")],
            [new SearchCategoryPart("ca1", "ce1", "pa1", "pe1"), new SearchCategoryPart("ca2", "ce2", null, null)]));

        Assert.Equal("b a n v1 az1 en1 c1 v2 az2 en2 c2 ca1 ce1 pa1 pe1 ca2 ce2", text);
    }
}

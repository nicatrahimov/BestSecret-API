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
            ["50 ml", "Qırmızı", "Red", "R1"],
            ["Qadın", "Women", "Ətirlər", "Perfumes"]));

        Assert.Equal("chanel etir perfume 50 ml qirmizi red r1 qadin women etirler perfumes", text);
    }

    [Fact]
    public void Skips_null_and_blank_parts()
    {
        var text = _composer.Compose(new ProductSearchTextParts(
            "Chanel", "", "Perfume", [null, "50 ml", null, null], ["Women", null, null, null]));

        Assert.Equal("chanel perfume 50 ml women", text);
    }
}

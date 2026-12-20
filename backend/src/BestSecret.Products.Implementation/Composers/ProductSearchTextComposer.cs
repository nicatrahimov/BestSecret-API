using BestSecret.Common.Text;

namespace BestSecret.Products.Implementation.Composers;

internal sealed class ProductSearchTextComposer(ISearchTextBuilder searchTextBuilder) : IProductSearchTextComposer
{
    public string Compose(ProductSearchTextParts parts) =>
        searchTextBuilder.Build(
        [
            parts.Brand,
            parts.NameAz,
            parts.NameEn,
            .. parts.Variants.SelectMany(v => new[] { v.Volume, v.ColorAz, v.ColorEn, v.ColorCode }),
            .. parts.Categories.SelectMany(c => new[] { c.NameAz, c.NameEn, c.ParentNameAz, c.ParentNameEn })
        ]);
}

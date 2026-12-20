using BestSecret.Common.Text;

namespace BestSecret.Products.Implementation.Composers;

internal sealed class ProductSearchTextComposer(ISearchTextBuilder searchTextBuilder) : IProductSearchTextComposer
{
    public string Compose(ProductSearchTextParts parts) =>
        searchTextBuilder.Build([parts.Brand, parts.NameAz, parts.NameEn, .. parts.VariantTexts, .. parts.CategoryTexts]);
}

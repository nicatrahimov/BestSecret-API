namespace BestSecret.Products.Implementation.Composers;

internal interface IProductSearchTextComposer
{
    string Compose(ProductSearchTextParts parts);
}

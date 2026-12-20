using System.Collections.Immutable;

namespace BestSecret.Products.Implementation.Composers;

/// <summary>Everything a product's search text is made of. The composer decides which fields count and in what order.</summary>
internal sealed record ProductSearchTextParts(
    string Brand,
    string NameAz,
    string NameEn,
    ImmutableList<SearchVariantPart> Variants,
    ImmutableList<SearchCategoryPart> Categories);

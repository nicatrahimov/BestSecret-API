using System.Collections.Immutable;

namespace BestSecret.Products.Implementation.Composers;

/// <summary>
/// Everything a product's search text is made of. <paramref name="VariantTexts"/> are the volumes, colours and codes of
/// all variants; <paramref name="CategoryTexts"/> are the names of all categories and their parents.
/// </summary>
internal sealed record ProductSearchTextParts(
    string Brand,
    string NameAz,
    string NameEn,
    ImmutableList<string?> VariantTexts,
    ImmutableList<string?> CategoryTexts);

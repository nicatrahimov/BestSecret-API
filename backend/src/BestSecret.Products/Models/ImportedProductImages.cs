using System.Collections.Immutable;

namespace BestSecret.Products.Models;

public sealed record ImportedProductImages(ImmutableList<string> Urls, ImmutableList<Stream> Files);
